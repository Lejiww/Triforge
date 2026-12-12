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
/// <c>--events6</c> (the plan's phase 6.B-C): what RPG Maker 2003's events have that ours lacked, made in the editor
/// with its windows and played in the engine. Movement: a move route made in the command's window (Link's, its steps by
/// their buttons, Link's greyed), a page that follows its own route; in the game: an event walking, jumping and turning,
/// Link walking his route by the game's walking, a blocked step skipped, "Wait for all movement", a page's route over
/// and over, an event under Link (never in his way) and one like him (in his way).
/// </summary>
internal static partial class SelfTest
{
    private static void Events6(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0;
        void Check(string what, bool good, string detail = "")
        {
            if (good) ok++; else failed++;
            Log($"events6: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle() { for (int i = 0; i < 20; i++) Pump(Task.Delay(20)); }
        var area = Find(w.Maps, MapKind.Area, 0x2c);
        w.Select(area); Pump(w.Open(area)); Settle();
        var book = w.BookModel;
        var made = (ScriptRef)w.TestNewScript(4, 4);
        var ev = book.Events.First(e => e.Id == made.Id);

        MapEvent Mark2(int id) { Pump(w.Open(area)); Settle(); return w.OpenEvents.First(e => e.Source is ScriptRef r && r.Id == id); }
        MapEvent Mark() { Pump(w.Open(area)); Settle(); return w.OpenEvents.First(e => e.Source is ScriptRef r && r.Id == ev.Id); }
        void InWindow(Action<EventWindow> act)
        {
            w.TestEventWindow = win =>
            {
                try { win.Show(); Dispatcher.UIThread.RunJobs(); act(win); }
                catch (Exception e) { Log("events6: the event window: " + e); }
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
        ComboBox Combo(Window cw, int i) { cw.UpdateLayout(); return cw.GetVisualDescendants().OfType<ComboBox>().Where(c => c.IsEffectivelyVisible).ElementAt(i); }
        void Pick(Window cw, int combo, int index) { Combo(cw, combo).SelectedIndex = index; Dispatcher.UIThread.RunJobs(); for (int i = 0; i < 4; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(10)); } }
        bool Enabled(Window cw, string text) { cw.UpdateLayout(); return cw.GetVisualDescendants().OfType<Button>().First(x => x.Content as string == text).IsEnabled; }

        // ---------------------------------------------------------------- movement, in the editor
        bool jumpGrey = false, upOn = false;
        InWindow(win =>
        {
            // Link's route: its steps by their buttons; what Link cannot do greyed
            InsertCommand(win, "route", cw =>
            {
                Pick(cw, 0, 1);   // Who: Link (after "This event")
                jumpGrey = !Enabled(cw, "Jump"); upOn = Enabled(cw, "Up");
                Press(cw, "Left"); Press(cw, "Left"); Press(cw, "Up"); Press(cw, "Face down");
            });
            // this event's route, waited for
            InsertCommand(win, "route", cw => { Press(cw, "Right"); Press(cw, "Jump"); Press(cw, "Turn around"); });
            InsertCommand(win, "waitroutes", _ => { });
        });
        var cmds = ev.Pages[0].Commands;
        var r0 = cmds.ElementAtOrDefault(0);
        Check("a move route for Link made by its buttons", r0?.Op == "route" && r0.Arg(0, -1) == 0 && EventRoute.Lines(r0.T).SequenceEqual(new[] { "Left", "Left", "Up", "Face down" }), r0 == null ? "none" : $"{string.Join(",", r0.N)}: {r0.T.Replace("\n", " / ")}");
        Check("Link's route: what Link cannot do greyed (a jump), the rest offered", jumpGrey && upOn);
        var r1 = cmds.ElementAtOrDefault(1);
        Check("this event's route: a tile, a jump, a turn; waited for", r1?.Op == "route" && r1.Arg(0, -1) == -1 && r1.Arg(3) == 1 && EventRoute.Lines(r1.T).SequenceEqual(new[] { "Right", "Jump 0 0", "Turn around" }), r1 == null ? "none" : $"{string.Join(",", r1.N)}: {r1.T.Replace("\n", " / ")}");
        Check("Wait for all movement", cmds.ElementAtOrDefault(2)?.Op == "waitroutes");
        string line = EventCommands.Describe(r0 ?? new EventCommand(), book);
        Check("the route said in the commands' list", line.StartsWith("Move route: Link: Left, Left, Up, Face down"), line);

        // the page's own route: chosen, its steps in its window
        ev.Pages[0].GameBehavior = false;
        ev.Pages[0].Sprite = (int)SpriteId.Elder;
        bool shown = false;
        InWindow(win =>
        {
            win.UpdateLayout();
            var move = win.GetVisualDescendants().OfType<ComboBox>().First(c => c.ItemsSource is IEnumerable<string> l && l.Contains("Follows its route"));
            move.SelectedIndex = 3; Dispatcher.UIThread.RunJobs(); for (int i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(10)); }
            win.UpdateLayout();
            shown = win.GetVisualDescendants().OfType<Button>().Any(b => b.Content as string == "Its route..." && b.IsEffectivelyVisible);
            w.TestRouteWindow = (rw, steps) => { rw.Show(); Dispatcher.UIThread.RunJobs(); Press(rw, "Down"); Press(rw, "Up"); Press(rw, "Wait"); rw.TestOk(); };
            Press(win, "Its route...");
            for (int i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(10)); }
            w.TestRouteWindow = null;
            var pri = win.GetVisualDescendants().OfType<ComboBox>().First(c => c.ItemsSource is IEnumerable<string> l && l.Any(x => x.StartsWith("Under Link")));
            pri.SelectedIndex = 0; Dispatcher.UIThread.RunJobs();
        });
        var pg = ev.Pages[0];
        Check("a page that follows its own route: its steps in its window", shown && pg.Move == EventMove.Route && pg.Route != null && pg.Route.SequenceEqual(new[] { "Down", "Up", "Wait 30" }), $"{pg.Move}: {string.Join(",", pg.Route ?? new())}");
        Check("its priority: under Link", pg.Priority == EventPriority.Below);
        var back = EventBook.FromJson(book.ToJson()).Events.First(e => e.Id == ev.Id).Pages[0];
        Check("written and read back (route, priority, stepping)", back.Route?.Count == 3 && back.Priority == EventPriority.Below && back.Stepping && back.Move == EventMove.Route);
        book.Events.Remove(ev);

        // a look for Link (the game's own, its green made red), as a .zspr to bring in
        string zspr = Path.Combine(folder, "events6.zspr");
        GameEngine.Run(() =>
        {
            var o = Game.Graphics.Link.Original;
            var pal = (byte[])o.Palette.Clone();
            for (int i = 0; i + 1 < pal.Length; i += 2) { int c = pal[i] | pal[i + 1] << 8; c = (c & 0x7c00) | (c & 0x1f) << 5 | (c >> 5 & 0x1f); pal[i] = (byte)c; pal[i + 1] = (byte)(c >> 8); }
            new LinkSprite(o.Sheet, pal) { Name = "Events6" }.SaveZspr(zspr);
            return 0;
        }).Wait();

        // a picture to bring in: 32 x 16, a gold frame around a red middle, transparent corners
        string png = Path.Combine(folder, "events6.png");
        {
            var px = new uint[32 * 16];
            for (int y = 0; y < 16; y++) for (int x = 0; x < 32; x++)
                px[y * 32 + x] = (x is 0 or 31) && (y is 0 or 15) ? 0u : x < 2 || x > 29 || y < 2 || y > 13 ? 0xff30c0f0u : 0xff2020d0u;
            Triforge.Editor.Controls.Png.Write(png, px, 32, 16);
        }

        // a sound to bring in: a short beep, 8-bit mono WAV
        string wav = Path.Combine(folder, "events6.wav");
        {
            int n = 1600;
            using var o = new BinaryWriter(File.Create(wav));
            o.Write("RIFF"u8.ToArray()); o.Write(36 + n); o.Write("WAVEfmt "u8.ToArray()); o.Write(16); o.Write((short)1); o.Write((short)1); o.Write(8000); o.Write(8000); o.Write((short)1); o.Write((short)8);
            o.Write("data"u8.ToArray()); o.Write(n);
            for (int i = 0; i < n; i++) o.Write((byte)(128 + (int)(60 * Math.Sin(i * 2 * Math.PI * 440 / 8000))));
        }

        // ---------------------------------------------------------------- the game's world, in the editor
        bool picShown = false;
        int textPages = -1;
        string findSeen = ""; int findPictures = 0, findShown = -2;
        bool pickerSeen = false; string pickerWhat = "";
        made = (ScriptRef)w.TestNewScript(5, 5);
        ev = book.Events.First(e => e.Id == made.Id);
        NumericUpDown Num(Window cw, int i) { cw.UpdateLayout(); return cw.GetVisualDescendants().OfType<NumericUpDown>().Where(c => c.IsEffectivelyVisible).ElementAt(i); }
        InWindow(win =>
        {
            InsertCommand(win, "tile", cw => { Num(cw, 0).Value = 7; Num(cw, 1).Value = 8; Num(cw, 2).Value = 3; Num(cw, 3).Value = 4; });
            InsertCommand(win, "chest", cw => Pick(cw, 1, 2));                       // chest 3 of the room chosen
            InsertCommand(win, "prize", cw => { Pick(cw, 0, 1); Pick(cw, 1, 4); });  // a crystal: crystal 5
            InsertCommand(win, "dungeonitem", cw => { Pick(cw, 0, 3); Pick(cw, 1, 2); });   // Eastern Palace's big key
            InsertCommand(win, "if", cw => { Pick(cw, 0, 13); Pick(cw, 1, 1); Pick(cw, 2, 6); });   // Link has crystal 7
            InsertCommand(win, "doors", cw => Pick(cw, 0, 1));
            InsertCommand(win, "sprite", cw => Pick(cw, 1, 1));            // waits until it is beaten
            InsertCommand(win, "if", cw => { Pick(cw, 0, 15); Num(cw, 0).Value = 3; });   // 3 enemies left at least
            InsertCommand(win, "waitenemies", cw => { });
            InsertCommand(win, "if", cw => { Pick(cw, 0, 1); Pick(cw, 2, 1); });   // a variable with another variable
            InsertCommand(win, "timer", cw => Num(cw, 0).Value = 90);
            InsertCommand(win, "waitkey", cw => Pick(cw, 0, 6));                   // the button B
            InsertCommand(win, "if", cw => { Pick(cw, 0, 18); Pick(cw, 1, 1); Num(cw, 0).Value = 2; });   // Link's shield at least 2
            InsertCommand(win, "tint", cw => Num(cw, 0).Value = 60);              // red 60 %
            InsertCommand(win, "shake", cw => { });
            InsertCommand(win, "weather", cw => Pick(cw, 0, 2));                   // snow
            InsertCommand(win, "balloon", cw => { Pick(cw, 0, 1); Pick(cw, 1, 3); });   // a heart over Link
            InsertCommand(win, "look", cw =>
            {
                Pick(cw, 0, 1);                                                    // Link
                w.TestImportPath = zspr;
                cw.UpdateLayout();
                var bring = cw.GetVisualDescendants().OfType<Button>().First(b => b.Content as string == "Bring in a .zspr...");
                bring.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                for (int i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(10)); }
                w.TestImportPath = null;
            });
            InsertCommand(win, "picture", cw =>
            {
                w.TestImportPath = png;
                cw.UpdateLayout();
                var bring = cw.GetVisualDescendants().OfType<Button>().First(b => b.Content as string == "Bring in a .png...");
                bring.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                for (int i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(10)); }
                w.TestImportPath = null;
                Num(cw, 4).Value = 200;                                            // zoom 200 %
                picShown = cw.GetVisualDescendants().OfType<Image>().Any(i => i.IsEffectivelyVisible && i.Width == 64);
            });
            InsertCommand(win, "movepicture", cw => { Num(cw, 1).Value = 40; Num(cw, 3).Value = 50; });
            InsertCommand(win, "soundfile", cw =>
            {
                w.TestImportPath = wav;
                cw.UpdateLayout();
                cw.GetVisualDescendants().OfType<Button>().First(b => b.Content as string == "Bring in a file...").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                for (int i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(10)); }
                w.TestImportPath = null;
                Num(cw, 0).Value = 70; Num(cw, 1).Value = -50;
            });
            InsertCommand(win, "musicvolume", cw =>
            {
                // the one window: the commands at the left, the last ones put in first, a search by words
                cw.UpdateLayout();
                var cl = cw.GetVisualDescendants().OfType<ListBox>().First();
                var names = cl.Items.OfType<ListBoxItem>().Select(i => i.Content as string).ToList();
                var search = cw.GetVisualDescendants().OfType<TextBox>().First(t => t.Name == "CommandSearch");
                search.Text = "music";
                Dispatcher.UIThread.RunJobs();
                var found = cl.Items.OfType<ListBoxItem>().Where(i => i.Tag is string).Select(i => i.Content as string).ToList();
                search.Text = "";
                Dispatcher.UIThread.RunJobs();
                pickerSeen = names.Count > 0 && names[0] == "PUT IN LAST" && names[1] == "Play a sound file" && found.Contains("Music volume") && found.Contains("Play a music file") && !found.Contains("Show text")
                    && cl.SelectedItem is ListBoxItem { Tag: "musicvolume" };
                pickerWhat = $"{string.Join(", ", names.Take(3))}; music: {string.Join(", ", found)}";
                cw.Show(); cw.UpdateLayout(); Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(200));
                Snap(cw, Path.Combine(folder, "events6_picker.png"));
                Pick(cw, 0, 1);
            });
            InsertCommand(win, "text", cw =>
            {
                cw.UpdateLayout();
                var tb = cw.GetVisualDescendants().OfType<TextBox>().First(t => t.AcceptsReturn);
                tb.Text = "This is a long text to see how the game's box lays it out in lines by itself, a page of three lines, then one more. You have ";
                tb.CaretIndex = tb.Text.Length;
                var nb = cw.GetVisualDescendants().OfType<NumericUpDown>().Last();
                nb.Value = 7;
                cw.GetVisualDescendants().OfType<Button>().First(b => b.Content as string == "[Var]").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                for (int i = 0; i < 20 && w.TestTextPreview?.Children.Count(c => c is Border) != 2; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(20)); }
                textPages = w.TestTextPreview?.Children.Count(c => c is Border) ?? -1;
                cw.Show(); cw.UpdateLayout(); Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(300));
                Snap(cw, Path.Combine(folder, "events6_text.png"));
            });
            // Find...: the sprites searched, with their pictures; Listen: a sound made (never played here)
            w.TestFindWindow = fw =>
            {
                fw.Show(); fw.UpdateLayout();
                var fl = fw.GetVisualDescendants().OfType<ListBox>().First();
                int all = fl.ItemCount;
                fw.GetVisualDescendants().OfType<TextBox>().First(t => t.Name == "ChoiceSearch").Text = "soldier";
                Dispatcher.UIThread.RunJobs();
                findSeen = $"{all} -> {fl.ItemCount}";
                fl.SelectedIndex = 0;
                for (int i = 0; i < 40; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(25)); }
                findPictures = fw.GetVisualDescendants().OfType<Image>().Count(im => im.Source != null);
                findShown = (fl.SelectedItem as ListBoxItem)?.Tag is int t ? t : -1;
                fw.Accept();
            };
            InsertCommand(win, "sprite", cw => { Press(cw, "Find..."); for (int i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(10)); } });
            w.TestFindWindow = null;
            w.TestPlacePick = pw => pw.TestChoose(new Avalonia.PixelPoint(9, 11));
            InsertCommand(win, "sprite", cw => { Press(cw, "Choose on the map..."); for (int i = 0; i < 20; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(20)); } });
            w.TestPlacePick = null;
            InsertCommand(win, "sound", cw =>
            {
                Engine.SoundPreview.Play(null);
                Press(cw, "▶ Listen");
                for (int i = 0; i < 200 && Engine.SoundPreview.Last == null; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(25)); }
            });
            InsertCommand(win, "callevent", cw => { Pick(cw, 0, 1); Num(cw, 0).Value = 2; });
            InsertCommand(win, "transfer", cw => { Pick(cw, 0, 1); Num(cw, 0).Value = 5; Num(cw, 1).Value = 9; Pick(cw, 2, 3); Pick(cw, 3, 1); });   // a room's tile, facing left, faded
        });
        cmds = ev.Pages[0].Commands;
        var tile = cmds.FirstOrDefault(c => c.Op == "tile");
        Check("Change a tile: its place and the tile it is made like", tile != null && tile.N.Take(4).SequenceEqual(new[] { 7, 8, 3, 4 }), tile == null ? "none" : string.Join(",", tile.N));
        var chest = cmds.FirstOrDefault(c => c.Op == "chest");
        Check("a chest of a room: the room shown is kept, its chest", chest != null && chest.T.StartsWith("room:") && chest.Arg(0) == 2 && chest.Arg(1) == 1, chest == null ? "none" : $"{chest.T} {string.Join(",", chest.N)}");
        var prize = cmds.FirstOrDefault(c => c.Op == "prize");
        Check("a crystal given (crystal 5)", prize != null && prize.Arg(0) == 1 && prize.Arg(1) == 5 && prize.Arg(2) == 1, prize == null ? "none" : string.Join(",", prize.N));
        var di = cmds.FirstOrDefault(c => c.Op == "dungeonitem");
        Check("a dungeon's big key (Eastern Palace)", di != null && di.Arg(0) == (int)DungeonId.EasternPalace && di.Arg(1) == 2 && di.Arg(2) == 1, di == null ? "none" : string.Join(",", di.N));
        var cond = cmds.FirstOrDefault(c => c.Op == "if");
        Check("a branch: Link has crystal 7", cond != null && cond.Arg(0) == 13 && cond.Arg(1) == 1 && cond.Arg(2) == 7, cond == null ? "none" : string.Join(",", cond.N));
        Check("doors closed", cmds.FirstOrDefault(c => c.Op == "doors")?.Arg(0) == 1);
        var spr = cmds.FirstOrDefault(c => c.Op == "sprite");
        Check("Show a sprite and wait until it is beaten", spr != null && spr.Arg(3) == 1 && EventCommands.Describe(spr, book).EndsWith("wait until it is beaten"), spr == null ? "none" : EventCommands.Describe(spr, book));
        var vv = cmds.FirstOrDefault(c => c.Op == "if" && c.Arg(0) == 1);
        Check("a branch: a variable compared with another variable", vv != null && vv.N.Length >= 5 && vv.Arg(4) == 1 && EventCommands.Describe(vv, book).Contains("variable ["), vv == null ? "none" : EventCommands.Describe(vv, book));
        var tm = cmds.FirstOrDefault(c => c.Op == "timer");
        Check("Timer: start, 1:30", tm != null && EventCommands.Describe(tm, book) == "Timer: start, 1:30", tm == null ? "none" : EventCommands.Describe(tm, book));
        var wk = cmds.FirstOrDefault(c => c.Op == "waitkey");
        Check("Wait for the button B", wk != null && wk.Arg(1) == 6 && EventCommands.Describe(wk, book).StartsWith("Wait for the button B into"), wk == null ? "none" : EventCommands.Describe(wk, book));
        var eq = cmds.FirstOrDefault(c => c.Op == "if" && c.Arg(0) == 18);
        Check("a branch: Link's shield at least 2", eq != null && eq.Arg(1) == 1 && eq.Arg(2) == 2, eq == null ? "none" : EventCommands.Describe(eq, book));
        var ti = cmds.FirstOrDefault(c => c.Op == "tint");
        Check("Tint the screen (red 60 %, its frames, waiting)", ti != null && ti.Arg(0) == 60 && ti.Arg(1) == 100 && ti.Arg(4) == 30 && ti.Arg(5) == 1, ti == null ? "none" : EventCommands.Describe(ti, book));
        Check("Shake the screen; snow", cmds.Any(c => c.Op == "shake" && c.Arg(0) == 30) && cmds.FirstOrDefault(c => c.Op == "weather")?.Arg(0) == 2);
        var bl = cmds.FirstOrDefault(c => c.Op == "balloon");
        Check("a heart over Link", bl != null && EventCommands.Describe(bl, book).StartsWith("Balloon over Link: Heart"), bl == null ? "none" : EventCommands.Describe(bl, book));
        var lk = cmds.FirstOrDefault(c => c.Op == "look");
        Check("Link's look: a .zspr brought in", lk != null && lk.Arg(0) == 0 && lk.T == "events6.zspr" && w.EventFiles.ContainsKey("looks/events6.zspr"), lk == null ? "none" : $"{EventCommands.Describe(lk, book)}, files {string.Join(",", w.EventFiles.Keys)}");
        var pc = cmds.FirstOrDefault(c => c.Op == "picture");
        Check("Show a picture: a PNG brought in, shown in the window, zoom 200 %, its middle at the screen's", pc != null && pc.T == "events6.png" && picShown && pc.Arg(5) == 200 && pc.Arg(1) == 128 && pc.Arg(3) == 1 && w.EventFiles.ContainsKey("pictures/events6.png"),
            pc == null ? "none" : $"{EventCommands.Describe(pc, book)}, preview {picShown}");
        var mp = cmds.FirstOrDefault(c => c.Op == "movepicture");
        Check("Move a picture (x 40, 50 %)", mp != null && mp.Arg(1) == 40 && mp.Arg(3) == 50, mp == null ? "none" : EventCommands.Describe(mp, book));
        var sf = cmds.FirstOrDefault(c => c.Op == "soundfile");
        Check("Play a sound file: a WAV brought in, 70 %, on the left", sf != null && sf.T == "events6.wav" && sf.Arg(0) == 70 && sf.Arg(1) == -50 && w.EventFiles.ContainsKey("sounds/events6.wav"), sf == null ? "none" : EventCommands.Describe(sf, book));
        Check("one window to put a command in: the last put in first, a search, the settings beside", pickerSeen, pickerWhat);
        Check("Music volume: half", cmds.FirstOrDefault(c => c.Op == "musicvolume")?.Arg(0) == 1);
        var tx = cmds.LastOrDefault(c => c.Op == "text");
        Check("Show text: [Var 7] put in by its button, the preview laid out in the game's box on 2 pages", tx != null && tx.T.EndsWith("You have [Var 7]") && textPages == 2, $"{textPages} pages, {tx?.T}");
        var spAt = cmds.LastOrDefault(c => c.Op == "sprite");
        Check("Show a sprite: its place chosen on the map's picture", spAt is { } && spAt.Arg(1) == 9 && spAt.Arg(2) == 11, spAt == null ? "none" : string.Join(",", spAt.N));
        var sp = cmds.Where(c => c.Op == "sprite").Reverse().Skip(1).FirstOrDefault();
        Check("Find...: the sprites searched by a word, with their pictures; the one chosen kept", sp != null && findShown >= 0 && sp.Arg(0) == findShown && findPictures > 0 && findSeen.Split(" -> ") is [var a1, var a2] && int.Parse(a2) is > 0 and var n2 && n2 < int.Parse(a1),
            $"{findSeen}, {findPictures} pictures, chosen {findShown}, command {sp?.Arg(0)}");
        {
            var kak = Engine.SoundPreview.Make(true, (int)MusicTrack.Kakariko, 4); Pump(kak);
            var dun = Engine.SoundPreview.Make(true, (int)MusicTrack.LightWorldDungeon, 4); Pump(dun);
            Engine.SoundPreview.Wav(Path.Combine(folder, "listen_kakariko.wav"), kak.Result);
            Engine.SoundPreview.Wav(Path.Combine(folder, "listen_dungeon.wav"), dun.Result);
            if (Engine.SoundPreview.Last != null) Engine.SoundPreview.Wav(Path.Combine(folder, "listen_sound.wav"), Engine.SoundPreview.Last);
            Check("Listen to music: Kakariko (the overworld's songs) and a dungeon's (the dungeons' songs)", Engine.SoundPreview.Loud(kak.Result) && Engine.SoundPreview.Loud(dun.Result));
        }
        Check("Listen: the sound chosen made by a sound chip apart (silent here)", Engine.SoundPreview.Loud(Engine.SoundPreview.Last), $"{Engine.SoundPreview.Last?.Length} samples");
        var ce = cmds.FirstOrDefault(c => c.Op == "callevent");
        Check("Call event: another event of the map, its page 2", ce != null && ce.Arg(0) > 0 && ce.Arg(1) == 2 && book.Events.Any(e => e.Id == ce.Arg(0)), ce == null ? "none" : EventCommands.Describe(ce, book));
        var tr = cmds.FirstOrDefault(c => c.Op == "transfer");
        Check("Transfer into a room's tile, facing left, faded", tr != null && tr.Arg(0) == 2 && tr.Arg(1) == 0x104 && tr.Arg(2) == 5 && tr.Arg(3) == 9 && tr.Arg(4) == 3 && tr.Arg(5) == 1,
            tr == null ? "none" : EventCommands.Describe(tr, book));
        var en = cmds.FirstOrDefault(c => c.Op == "if" && c.Arg(0) == 15);
        Check("a branch: 3 enemies left at least; Wait until the enemies are beaten", en?.Arg(1) == 3 && cmds.Any(c => c.Op == "waitenemies"), en == null ? "none" : EventCommands.Describe(en, book));
        line = EventCommands.Describe(cond ?? new EventCommand(), book);
        Check("the world's commands said in words", line == "If Link has the Crystal 7" && EventCommands.Describe(prize ?? new EventCommand(), book) == "Give the Crystal 5", line);
        book.Events.Remove(ev);

        // ---------------------------------------------------------------- in the game
        var t = GameEngine.Run(() => Play6(folder));
        Pump(t);
        foreach (var (what, good, detail) in t.Result) Check(what, good, detail);

        // to see in the real game (events6_testhere.txt): Link comes into the area: snow, a warm tint, a heart over him, his look (red), a picture sliding right, the timer starts, a number is asked, then Link faded into the sanctuary on its carpet
        // ---------------------------------------------------------------- the list of commands: several lines, duplicate, undo, into a block, drag
        {
            made = (ScriptRef)w.TestNewScript(6, 6);
            ev = book.Events.First(e => e.Id == made.Id);
            EventCommand Wt(int n) => new() { Op = "wait", N = new[] { n } };
            var ifb = EventCommands.Make("if");
            ev.Pages[0].Commands = new List<EventCommand> { Wt(1), Wt(2), ifb[0], Wt(3), ifb[1], Wt(4), ifb[2], Wt(5) };
            var seen = new List<string>();
            bool elseAlone = false;
            InWindow(win =>
            {
                var list = Commands(win);
                string Seq() => string.Concat(list.Items.OfType<ListBoxItem>().Select(i => (i.Content as string ?? "").Trim()).Select(t =>
                    t.Contains("Wait ") ? new string(t.Where(char.IsDigit).ToArray()) : t.EndsWith("Else") ? "E" : t.EndsWith("End") ? "N" : t == "◆" ? "" : "I"));
                void Key(Avalonia.Input.Key k, Avalonia.Input.KeyModifiers m)
                {
                    list.RaiseEvent(new Avalonia.Input.KeyEventArgs { RoutedEvent = Avalonia.Input.InputElement.KeyDownEvent, Key = k, KeyModifiers = m });
                    Dispatcher.UIThread.RunJobs();
                }
                void Choose(params int[] lines) { list.Selection.Clear(); foreach (int i in lines) list.Selection.Select(i); Dispatcher.UIThread.RunJobs(); }
                var ctrl = Avalonia.Input.KeyModifiers.Control; var alt = Avalonia.Input.KeyModifiers.Alt;
                seen.Add(Seq());                                         // 12I3E4N5
                Choose(0, 1); Key(Avalonia.Input.Key.D, ctrl); seen.Add(Seq());       // 1212I3E4N5
                Key(Avalonia.Input.Key.Z, ctrl); seen.Add(Seq());                     // undone
                Key(Avalonia.Input.Key.Y, ctrl); Key(Avalonia.Input.Key.Z, ctrl);     // redone, undone again
                Choose(7); Key(Avalonia.Input.Key.Up, alt); seen.Add(Seq());          // 12I3E45N: into the block's end
                Key(Avalonia.Input.Key.Up, alt); Key(Avalonia.Input.Key.Up, alt); seen.Add(Seq());   // 12I35E4N: into its first part
                Key(Avalonia.Input.Key.Down, alt); Key(Avalonia.Input.Key.Down, alt); Key(Avalonia.Input.Key.Down, alt); Key(Avalonia.Input.Key.Down, alt); seen.Add(Seq());   // 12I3E4N5: out again
                w.TestCommandDrag(0, 8); seen.Add(Seq());                           // 2I3E4N51: dragged to the end
                Choose(1, 2); Key(Avalonia.Input.Key.X, ctrl); seen.Add(Seq());       // 251: the block cut whole (its first two lines chosen)
                Choose(1); Key(Avalonia.Input.Key.V, ctrl); seen.Add(Seq());          // 2I3E4N51: pasted back
                Choose(3); Key(Avalonia.Input.Key.Delete, Avalonia.Input.KeyModifiers.None); elseAlone = Seq() == "2I3E4N51";   // an "Else" alone: not deleted
            });
            Check("the list of commands: several lines duplicated, undone and redone; a line into a block and out with Alt+Up / Down; dragged; a block cut and pasted whole",
                seen.SequenceEqual(new[] { "12I3E4N5", "1212I3E4N5", "12I3E4N5", "12I3E45N", "12I35E4N", "12I3E4N5", "2I3E4N51", "251", "2I3E4N51" }) && elseAlone, string.Join(" ", seen) + $", else alone {elseAlone}");
            book.Events.Remove(ev);
        }

        // ---------------------------------------------------------------- checks at OK, questions before deleting or closing; a new event is a person
        {
            made = (ScriptRef)w.TestNewScript(7, 7);
            ev = book.Events.First(e => e.Id == made.Id);
            Check("a new event is a person, not the game's enemy with its behavior", !ev.Pages[0].GameBehavior);
            ev.Pages[0].Trigger = EventTrigger.Autorun;
            ev.Pages[0].Commands = new List<EventCommand> { new() { Op = "wait", N = new[] { 5 } }, new() { Op = "jump", T = "nowhere" }, new() { Op = "common", N = new[] { 999 } } };
            ev.Pages.Add(new EventPage { Commands = { new() { Op = "wait", N = new[] { 1 } } } });
            string first = null, second = "?";
            var asked = new List<string>();
            w.TestAnswer = t => { asked.Add(t); return t == "Close" ? 1 : 1; };   // keep the page; throw the changes away
            w.TestEventWindow = win =>
            {
                win.Show(); Dispatcher.UIThread.RunJobs();
                first = win.TestOk();
                Press(win, "Delete page"); Dispatcher.UIThread.RunJobs();            // asked, kept
                win.GetVisualDescendants().OfType<TextBox>().First().Text = "Renamed";  // a change...
                Dispatcher.UIThread.RunJobs();
                win.TestCancel(); for (int i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(10)); }   // ...thrown away
            };
            Pump(w.EditEvent(Mark2(ev.Id))); Settle();
            bool thrown = w.BookModel.Events.First(e => e.Id == ev.Id) is { Name: not "Renamed", Pages.Count: 2 };
            w.TestEventWindow = win => { win.Show(); Dispatcher.UIThread.RunJobs(); win.TestOk(); second = win.TestOk(); };
            Pump(w.EditEvent(Mark2(ev.Id))); Settle();
            Check("OK warns once: a jump to no label, a deleted common event, an Autorun nothing stops; OK again keeps it",
                first != null && first.Contains("\"nowhere\"") && first.Contains("999") && first.Contains("Autorun") && second == null, first);
            Check("a page with commands deleted only once asked; closed with a change: asked, the change thrown away",
                asked.SequenceEqual(new[] { "Delete the page", "Close" }) && thrown, string.Join(", ", asked) + $", thrown {thrown}");
            asked.Clear();
            w.TestAnswer = t => { asked.Add(t); return 0; };
            w.TestEventWindow = win => { win.Show(); Dispatcher.UIThread.RunJobs(); Press(win, "Delete event"); for (int i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(10)); } };
            Pump(w.EditEvent(Mark2(ev.Id))); Settle();
            Check("Delete event: asked first, then deleted", asked.SequenceEqual(new[] { "Delete the event" }) && !w.BookModel.Events.Any(e => e.Id == ev.Id), string.Join(", ", asked));
            w.TestAnswer = null; w.TestEventWindow = null;
            book = w.BookModel;   // (put back as it was by Cancel: another book)
        }

        // ---------------------------------------------------------------- a whole event copied on the map and pasted in another map
        {
            int qid = ((ScriptRef)w.TestNewQuick("chest", 12, 12)).Id;
            Pump(w.Open(area)); Settle();
            var g = w.MapGrid;
            var cell = new Avalonia.PixelPoint(12, 12);
            w.TestKey(Avalonia.Input.Key.Escape); w.SetLayer(EditLayer.Events); Settle();   // (the events: their layer's)
            g.TestMove(cell, Avalonia.Input.KeyModifiers.None); g.TestButton(Avalonia.Input.MouseButton.Left, cell, Avalonia.Input.KeyModifiers.None); g.TestUp(cell); Settle();
            w.TestKey(Avalonia.Input.Key.C, Avalonia.Input.KeyModifiers.Control); Settle();
            var kak = Find(w.Maps, MapKind.Area, 0x18);
            w.Select(kak); Pump(w.Open(kak)); Settle();
            int before = w.BookModel.Events.Count;
            w.MapGrid.TestMove(new Avalonia.PixelPoint(5, 6), Avalonia.Input.KeyModifiers.None);
            w.TestKey(Avalonia.Input.Key.V, Avalonia.Input.KeyModifiers.Control); Settle();
            var src = w.BookModel.Events.First(e => e.Id == qid);
            var pasted = w.BookModel.Events.LastOrDefault(e => e.Map == "area:18");
            Check("a whole event (its pages, its commands) copied with Ctrl+C and pasted in another map with Ctrl+V, a new id",
                w.BookModel.Events.Count == before + 1 && pasted != null && pasted.Id != qid && pasted.X == 5 && pasted.Y == 6 && pasted.Pages.Count == src.Pages.Count
                && pasted.Pages[0].Commands.Select(c => c.Op).SequenceEqual(src.Pages[0].Commands.Select(c => c.Op)),
                pasted == null ? $"nothing pasted ({w.BookModel.Events.Count - before})" : $"{pasted.Id} at {pasted.X},{pasted.Y}, {pasted.Pages.Count} pages");
            if (pasted != null) w.BookModel.Events.Remove(pasted);
            w.BookModel.Events.RemoveAll(e => e.Id == qid);
            w.Select(area); Pump(w.Open(area)); Settle();
            book = w.BookModel;
        }

        // ---------------------------------------------------------------- the switches' list: a name, and where it is used
        {
            made = (ScriptRef)w.TestNewScript(8, 8);
            ev = book.Events.First(e => e.Id == made.Id);
            ev.Name = "Gatekeeper";
            ev.Pages[0].Commands = new List<EventCommand> { new() { Op = "switch", N = new[] { 4, 6, 1 } }, new() { Op = "text", T = "You have [Var 77]." } };
            ev.Pages.Add(new EventPage { Switch1 = 5 });
            List<string> swUses = null, varUses = null;
            w.TestNameWindow = nw =>
            {
                nw.Show(); nw.TestName(5, "Gate opened"); Dispatcher.UIThread.RunJobs();
                swUses = nw.TestUses.ToList();
                Snap(nw, Path.Combine(folder, "events6_switches.png"));
                nw.TestOk();
            };
            Pump(w.EditNames(false));
            w.TestNameWindow = nw => { nw.Show(); nw.TestName(77, ""); Dispatcher.UIThread.RunJobs(); varUses = nw.TestUses.ToList(); nw.TestOk(); };
            Pump(w.EditNames(true));
            w.TestNameWindow = null;
            book = w.BookModel;
            Check("Switches: 0005 named, where it is used listed (a Control switches 4-6, a page's condition)",
                book.SwitchName(5) == "Gate opened" && swUses?.Count == 2 && swUses[0].Contains("Gatekeeper, page 1, line 1") && swUses[1].Contains("page 2: its condition"), string.Join(" | ", swUses ?? new()));
            Check("Variables: 0077 used by a text's [Var 77]", varUses?.Count == 1 && varUses[0].Contains("line 2"), string.Join(" | ", varUses ?? new()));
            book.Events.RemoveAll(e => e.Id == made.Id);
        }

        // ---------------------------------------------------------------- the 16 sprites: counted under the map
        {
            Pump(w.Open(area)); Settle();
            int n0 = w.SpriteCount();
            string t0 = w.SpriteCountText;
            var added = new List<int>();
            for (int i = 0; i < 17 - n0; i++)
            {
                var sr = (ScriptRef)w.TestNewScript(2 + i, 30);
                var se = w.BookModel.Events.First(e => e.Id == sr.Id);
                se.Pages[0].Sprite = (int)SpriteId.Elder; se.Pages[0].GameBehavior = true;
                added.Add(sr.Id);
            }
            Pump(w.Open(area)); Settle();
            string t1 = w.SpriteCountText;
            Snap(w, Path.Combine(folder, "events6_sprites.png"));
            w.BookModel.Events.RemoveAll(e => added.Contains(e.Id));
            Pump(w.Open(area)); Settle();
            Check("the game's sprites counted under the map; past 16 it says so", t0 == $"Sprites {n0} / 16" && t1 == "Sprites 17 / 16: the game runs 16 at once" && w.SpriteCount() == n0, $"{t0} -> {t1}");
            book = w.BookModel;
        }

        // quick events: one of each, ready
        foreach (var (k, _) in MainWindow.QuickEvents)
        {
            int qid = ((ScriptRef)w.TestNewQuick(k, 10, 10)).Id;
            var q = w.BookModel.Events.First(e => e.Id == qid);
            bool good = k switch
            {
                "person" => q.Pages[0] is { Sprite: >= 0, GameBehavior: false, Trigger: EventTrigger.Action } p0 && p0.Commands.Any(c => c.Op == "text"),
                "sign" => q.Pages[0] is { Sprite: -1, Trigger: EventTrigger.Action } p1 && p1.Commands.Any(c => c.Op == "text"),
                "chest" => q.Pages.Count == 2 && q.Pages[0].Commands.Any(c => c.Op == "item") && q.Pages[1].SelfSwitch == "A",
                _ => q.Pages[0] is { Trigger: EventTrigger.Touch } p2 && p2.Commands.Any(c => c.Op == "transfer"),
            };
            Check($"quick event: {k}", good, string.Join(" / ", q.Pages.Select(p => string.Join(", ", p.Commands.Select(c => c.Op)))));
            w.BookModel.Events.Remove(q);
        }
        made = (ScriptRef)w.TestNewScript(2, 2);
        ev = book.Events.First(e => e.Id == made.Id);
        ev.Pages[0].Trigger = EventTrigger.Enter;
        EventCommand Cm(string op, params int[] n) => new() { Op = op, N = n };
        ev.Pages[0].Commands = new List<EventCommand> { Cm("weather", 2, 6), Cm("tint", 100, 85, 70, 100, 30, 0), Cm("balloon", 0, 3, 1),
            new EventCommand { Op = "look", N = new[] { 0, 0 }, T = "events6.zspr" },
            new EventCommand { Op = "picture", N = new[] { 1, 60, 100, 1, 100, 300 }, T = "events6.png" }, Cm("movepicture", 1, 200, 100, 60, 300, 40, 0), Cm("timer", 0, 75), Cm("inputnumber", 1, 3), Cm("selfswitch", 0, 1),
            Cm("erasepicture", 1), Cm("transfer", 2, 0x12, 15, 20, 2, 1) };
        ev.Pages.Add(new EventPage { SelfSwitch = "A" });
        Check("saved with an event: the timer and a number asked", w.Save());
        Check("the .zspr brought in saved into the game data", File.Exists(Path.Combine(folder, "roms", "TEST", GameDatabase.PicturesFolder, "looks", "events6.zspr")) && w.EventFiles.Count == 0);
        File.WriteAllText(Path.Combine(folder, "events6_testhere.txt"), "a:2C:20:20:1 | 600-604:16;640-644:128;680-684:256");
        Log($"events6: {ok} OK, {failed} FAILED of {ok + failed}");
    }

    // the commands played: Link put in Link's House's area, the frames run as the game runs them
    private static List<(string, bool, string)> Play6(string folder)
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
        void Frames(int n) { for (int f = 0; f < n; f++) Frame(Buttons.None); }
        // Link on open grass: a place where he walks 3 tiles each way straight (no wall to slide along), found once
        (int, int)? free = null;
        (int X, int Y) Warp(int tx, int ty)
        {
            Game.World.ModWorlds.Warp(null, 0x2c, tx, ty);
            for (int f = 0; f < 300 && !(main_module_index == 9 && submodule_index == 0 && f > 20); f++) ZeldaRtl.RunFrame(0);
            link_player_handler_state = 0;
            link_direction_facing = 2;
            for (int f = 0; f < 4; f++) ZeldaRtl.RunFrame(0);
            return MapEventRunner.LinkCell("area:2C");
        }
        bool Straight(Buttons way, int frames)
        {
            int x = link_x_coord, y = link_y_coord;
            for (int f = 0; f < frames; f++) ZeldaRtl.RunFrame((int)way);
            int dx = Math.Abs(link_x_coord - x), dy = Math.Abs(link_y_coord - y);
            return way is Buttons.Left or Buttons.Right ? dx >= 40 && dy == 0 : dy >= 40 && dx == 0;
        }
        (int X, int Y) PutLink(int tx, int ty)
        {
            if (free == null)
                foreach (var (x, y) in new[] { (tx, ty), (20, 22), (12, 24), (26, 20), (16, 26), (22, 14), (8, 26), (26, 26), (14, 20), (20, 26), (6, 20) })
                {
                    Warp(x, y);
                    if (Straight(Buttons.Left, 30) && Straight(Buttons.Up, 30) && Straight(Buttons.Right, 60) && Straight(Buttons.Down, 60)) { free = (x, y); break; }
                }
            var (fx, fy) = free ?? (tx, ty);
            return Warp(fx, fy);
        }
        // an event's place in world pixels (its tile's top left)
        (int X, int Y) Home(int tx, int ty) => (4 * 512 + tx * 16, 5 * 512 + ty * 16);
        EventCommand C(string op, params int[] n) => new() { Op = op, N = n };
        EventCommand Route(int who, int wait, params string[] steps) => new() { Op = "route", N = new[] { who, 0, 1, wait }, T = string.Join("\n", steps) };
        ScriptEvent E(int id, int x, int y, params EventPage[] pages) => new() { Id = id, Name = $"E{id}", Map = "area:2C", X = x, Y = y, Pages = pages.ToList() };
        EventPage Figure(EventTrigger trigger, params EventCommand[] cmds) => new() { Trigger = trigger, Sprite = (int)SpriteId.Elder, GameBehavior = false, Commands = cmds.ToList() };
        void Play(EventBook b) { r.Reset(); r.Use(b); Frames(4); }

        var (cx, cy) = PutLink(24, 24);
        int lx0 = link_x_coord, ly0 = link_y_coord;

        // an event walks, jumps, turns (its own route, waited for), then goes on
        {
            var b = new EventBook { Events = { E(1, cx + 2, cy - 3, Figure(EventTrigger.Enter, Route(-1, 1, "Right", "Down", "Jump 1 0", "Face up"), C("variable", 40, 40, 1, 0, 1, 0))) } };
            int v = r.Variable(40);
            Play(b);
            var s = r.LookOf(1);
            var (x0, y0) = Home(cx + 2, cy - 3);
            bool midway = false;
            for (int f = 0; f < 400 && r.Busy; f++) { Frame(Buttons.None); if (r.Variable(40) != v && s != null && !EventActorType.RouteDone(s)) midway = true; }
            var st = s?.Data<EventActorType.State>();
            res.Add(("an event's route: a tile right, a tile down, a jump, facing up", s != null && s.X == x0 + 32 && s.Y == y0 + 16 && st?.Facing == (int)Facing.Up && st.Z == 0,
                s == null ? "no look" : $"({x0},{y0}) -> ({s.X},{s.Y}), facing {(Facing)(st?.Facing ?? 0)}"));
            res.Add(("waited for: what follows ran once it was done", r.Variable(40) == v + 1 && !midway, $"variable 40: {v} -> {r.Variable(40)}"));
        }

        // Link walks his route the game's way (left, left, up), then faces down; the player's buttons not his meanwhile
        {
            PutLink(24, 24);
            lx0 = link_x_coord; ly0 = link_y_coord;
            var b = new EventBook { Events = { E(2, 0, 0, new EventPage { Trigger = EventTrigger.Enter, Commands = { Route(0, 1, "Left", "Left", "Up", "Face down"), C("variable", 41, 41, 1, 0, 1, 0) } }) } };
            int v = r.Variable(41);
            Play(b);
            for (int f = 0; f < 400 && r.Busy; f++) Frame(Buttons.Right);   // (the player's right: not his while he walks)
            res.Add(("Link's route: two tiles left, one up, then facing down", link_x_coord == lx0 - 32 && link_y_coord == ly0 - 16 && link_direction_facing == 2 && r.Variable(41) == v + 1,
                $"({lx0},{ly0}) -> ({link_x_coord},{link_y_coord}), facing {link_direction_facing}, variable 41 {v} -> {r.Variable(41)}"));
        }

        // a blocked step skipped: an event that walks into a wall goes on with the next step
        {
            PutLink(24, 24);
            (cx, cy) = MapEventRunner.LinkCell("area:2C");
            // Link's House's wall: the event put below the house and walking up into it
            var b = new EventBook { Events = { E(3, cx, cy - 2, Figure(EventTrigger.Enter, Route(-1, 1, "Up", "Up", "Up", "Up", "Up", "Up", "Up", "Up", "Up", "Up", "Up", "Up", "Up", "Up", "Up", "Face left"))) } };
            Play(b);
            var s = r.LookOf(3);
            int y0 = s?.Y ?? -1;
            for (int f = 0; f < 900 && r.Busy; f++) Frame(Buttons.None);
            var st = s?.Data<EventActorType.State>();
            res.Add(("blocked steps skipped: the route goes on to its end", s != null && !r.Busy && st?.Facing == (int)Facing.Left && st.RouteDone, s == null ? "no look" : $"y {y0} -> {s.Y}, busy {r.Busy}, facing {(Facing)(st?.Facing ?? 0)}"));
        }

        // Wait for all movement: Link's route not waited by its command, waited by the next one
        {
            PutLink(24, 24);
            lx0 = link_x_coord;
            var b = new EventBook { Events = { E(4, 0, 0, new EventPage { Trigger = EventTrigger.Enter, Commands = { Route(0, 0, "Right", "Right"), C("variable", 42, 42, 1, 0, 1, 0), C("waitroutes"), C("variable", 43, 43, 1, 0, 1, 0) } }) } };
            int v42 = r.Variable(42), v43 = r.Variable(43);
            Play(b);
            Frame(Buttons.None);
            bool firstAtOnce = r.Variable(42) == v42 + 1 && r.Variable(43) == v43;
            int at = link_x_coord;
            for (int f = 0; f < 400 && r.Busy; f++) Frame(Buttons.None);
            res.Add(("Wait for all movement: the command after waits until Link's route is done", firstAtOnce && r.Variable(43) == v43 + 1 && link_x_coord == lx0 + 32,
                $"at once {firstAtOnce} (x {at}), then x {lx0} -> {link_x_coord}, variable 43 {v43} -> {r.Variable(43)}"));
        }

        // a page's own route, over and over (down, up): it goes and comes back
        {
            PutLink(24, 24);
            (cx, cy) = MapEventRunner.LinkCell("area:2C");
            var b = new EventBook { Events = { E(5, cx + 3, cy, new EventPage { Sprite = (int)SpriteId.Elder, GameBehavior = false, Move = EventMove.Route, Route = new() { "Down", "Up" } }) } };
            Play(b);
            var s = r.LookOf(5);
            int y0 = Home(cx + 3, cy).Y, most = y0, back = 0;
            for (int f = 0; f < 240; f++) { Frame(Buttons.None); if (s != null) { most = Math.Max(most, s.Y); if (most == y0 + 16 && s.Y == y0) back++; } }
            res.Add(("a page's own route over and over: down a tile, back up, again", s != null && most == y0 + 16 && back > 0, s == null ? "no look" : $"y {y0}, lowest {most}, back {back} frames"));
        }

        // under Link: never in his way; like him: in his way
        foreach (var pri in new[] { EventPriority.Below, EventPriority.Same })
        {
            PutLink(24, 24);
            (cx, cy) = MapEventRunner.LinkCell("area:2C");
            var b = new EventBook { Events = { E(6, cx - 2, cy, new EventPage { Sprite = (int)SpriteId.Elder, GameBehavior = false, Priority = pri }) } };
            Play(b);
            int x0 = link_x_coord;
            for (int f = 0; f < 50; f++) Frame(Buttons.Left);
            int went = x0 - link_x_coord;
            res.Add((pri == EventPriority.Below ? "an event under Link: he walks over it" : "an event like Link: in his way", pri == EventPriority.Below ? went > 40 : went < 24, $"Link went {went} pixels left"));
        }
        // ---------------------------------------------------------------- the game's world
        // a tile changed: now, and again when Link comes back into the map (kept in the game file)
        {
            PutLink(24, 24);
            (cx, cy) = MapEventRunner.LinkCell("area:2C");
            int at = cx + 2;
            ushort Map16(int tx, int ty) => Get_overworld_tileattr((((5 * 512 + ty * 16) - overworld_offset_base_y) & overworld_offset_mask_y) * 8 + (((4 * 512 + tx * 16) >> 3) - overworld_offset_base_x & overworld_offset_mask_x) >> 1);
            int was = Map16(at, cy), fx = -1, fy = cy;
            for (int x = 0; x < 32 && fx < 0; x++) for (int y = 0; y < 32 && fx < 0; y++) if (Map16(x, y) != was && Map16(x, y) != 0) (fx, fy) = (x, y);
            int want = fx >= 0 ? Map16(fx, fy) : -1;
            var b = new EventBook { Events = { E(10, 0, 0, new EventPage { Trigger = EventTrigger.Enter, Commands = { C("tile", at, cy, fx, fy), C("selfswitch", 0, 1) } }, new EventPage { SelfSwitch = "A" }) } };
            Play(b);
            Frames(10);
            int now = Map16(at, cy);
            Warp(20, 20);
            Game.World.ModWorlds.Warp(null, 0x18, 20, 20);
            for (int f = 0; f < 300 && !(MapEventRunner.MapNow() == "area:18" && submodule_index == 0 && f > 20); f++) Frame(Buttons.None);
            Game.World.ModWorlds.Warp(null, 0x2c, 20, 20);
            for (int f = 0; f < 300 && !(MapEventRunner.MapNow() == "area:2C" && submodule_index == 0 && f > 20); f++) Frame(Buttons.None);
            Frames(10);
            int again = Map16(at, cy);
            res.Add(("Change a tile: made like the other one now, and again when Link comes back", now == want && again == want && want != was, $"{was:X} -> {now:X} (like ({fx},{fy}): {want:X}), back again: {again:X}"));
        }

        // the world's marks: a chest, a boss, the story, a dungeon's big key, a crystal; each tested by a branch
        {
            PutLink(24, 24);
            byte story = sram_progress_indicator, crystals = link_has_crystals;
            var ep = Game.World.Dungeons[DungeonId.EasternPalace];
            bool hadKey = ep.HasBigKey;
            var room = Game.World.Rooms[0x104];
            int flags = room.Flags;
            EventCommand If(int kind, int a, int b2, string t = "") => new() { Op = "if", N = new[] { kind, a, b2, 0 }, T = t };
            EventCommand Var(int n) => C("variable", n, n, 0, 0, 1, 0);
            var cmds2 = new List<EventCommand>
            {
                new() { Op = "chest", N = new[] { 1, 1 }, T = "room:104" }, If(9, 1, 0, "room:104"), Var(50), C("end"),
                new() { Op = "boss", N = new[] { 1 }, T = "room:104" }, If(10, 0, 0, "room:104"), Var(51), C("end"),
                C("story", 2), If(11, 2, 0), Var(52), C("end"),
                C("dungeonitem", (int)DungeonId.EasternPalace, 2, 1), If(12, (int)DungeonId.EasternPalace, 2), Var(53), C("end"),
                C("prize", 1, 5, 1), If(13, 1, 5), Var(54), C("end"), If(14, 1, 1), Var(55), C("end"),
                C("prize", 1, 5, 0), If(13, 1, 5), C("else"), Var(56), C("end"),
                new() { Op = "chest", N = new[] { 1, 0 }, T = "room:104" }, If(9, 1, 0, "room:104"), C("else"), Var(57), C("end"),
            };
            foreach (var n in Enumerable.Range(50, 8)) r.SetVariable(n, 0);
            link_has_crystals = 0;
            var b = new EventBook { Events = { E(11, 0, 0, new EventPage { Trigger = EventTrigger.Enter, Commands = cmds2 }) } };
            Play(b);
            for (int f = 0; f < 60 && r.Busy; f++) Frame(Buttons.None);
            var got = Enumerable.Range(50, 8).Select(n => r.Variable(n)).ToList();
            res.Add(("a chest marked opened, then closed again (its branch each time)", got[0] == 1 && got[7] == 1 && !room.IsChestOpened(1), string.Join(",", got)));
            res.Add(("a room's boss marked beaten (its branch)", got[1] == 1 && (room.Flags & 0x800) != 0, $"flags {flags:X} -> {room.Flags:X}"));
            res.Add(("the story's step changed (its branch)", got[2] == 1 && sram_progress_indicator == 2, $"step {story} -> {sram_progress_indicator}"));
            res.Add(("Eastern Palace's big key given (its branch)", got[3] == 1 && ep.HasBigKey, ""));
            res.Add(("crystal 5 given, counted, taken back (its branches)", got[4] == 1 && got[5] == 1 && got[6] == 1 && link_has_crystals == 0, $"crystals {link_has_crystals:X}"));
            sram_progress_indicator = story; link_has_crystals = crystals; ep.HasBigKey = hadKey; room.Flags = flags;
        }

        // the room's shutter doors closed, then opened: the game's animation played each time (in Link's House)
        {
            PutLink(24, 24);
            var b = new EventBook { Events = { new ScriptEvent { Id = 12, Name = "E12", Map = "room:104", Pages = { new EventPage { Trigger = EventTrigger.Enter, Commands = {
                C("doors", 1), C("variable", 58, 58, 0, 0, 1, 0), C("doors", 0), C("variable", 59, 59, 0, 0, 1, 0), C("tile", 8, 20, 1, 10) } } } },
                E(13, 0, 0, new EventPage { Trigger = EventTrigger.Enter, Commands = { C("transfer", 1, (int)EntranceId.LinksHouse) } }) } };
            r.SetVariable(58, 0); r.SetVariable(59, 0);
            Play(b);
            bool animated = false, was5 = false;
            int runs = 0, first = -1;
            for (int f = 0; f < 1500 && !(MapEventRunner.MapNow() == "room:104" && !r.Busy && r.Variable(59) == 1); f++)
            {
                Frame(main_module_index == 0x0e && submodule_index == 2 && f % 16 < 2 ? Buttons.A : Buttons.None);   // (a game text in the house: read)
                if (first < 0 && MapEventRunner.MapNow() == "room:104") first = dung_flag_trapdoors_down;
                bool is5 = submodule_index == 5 && main_module_index == 7;
                if (is5) animated = true;
                if (is5 && !was5) runs++;
                was5 = is5;
            }
            int Cell(int tx, int ty, int k) => (ty * 2 + k / 2) * 64 + tx * 2 + k % 2;
            // (the wall at (1, 10) put on the floor at (8, 20): its neighbour (9, 20) still floor)
            bool same = Enumerable.Range(0, 4).All(k => Get_dung_bg2(Cell(8, 20, k)) == Get_dung_bg2(Cell(1, 10, k)) && Get_dung_bg2_attr_table(Cell(8, 20, k)) == Get_dung_bg2_attr_table(Cell(1, 10, k)));
            bool other = Get_dung_bg2_attr_table(Cell(9, 20, 0)) != Get_dung_bg2_attr_table(Cell(8, 20, 0));
            res.Add(("a room's tile made like another (its look and what Link meets there)", same && other, string.Join(" ", Enumerable.Range(0, 4).Select(k => $"{Get_dung_bg2(Cell(8, 20, k)):X}/{Get_dung_bg2(Cell(1, 10, k)):X} attr {Get_dung_bg2_attr_table(Cell(8, 20, k)):X}")) + $", beside: attr {Get_dung_bg2_attr_table(Cell(9, 20, 0)):X}"));
            res.Add(("the room's doors closed then opened, the game's animation each time it changes them", animated && runs == (first == 0 ? 2 : 1) && dung_flag_trapdoors_down == 0 && r.Variable(59) == 1,
                $"in {MapEventRunner.MapNow()} (module {main_module_index:X}/{submodule_index:X}, room {dungeon_room_index:X}, {r.Where()}), down at first {first}, animations {runs}, down {dung_flag_trapdoors_down}, variables {r.Variable(58)},{r.Variable(59)}"));
        }
        // ---------------------------------------------------------------- enemies
        {
            PutLink(24, 24);
            foreach (var e in Game.Actors.Enemies.Alive.ToList()) e.Remove();
            (cx, cy) = MapEventRunner.LinkCell("area:2C");
            EventCommand Var(int n) => C("variable", n, n, 0, 0, 1, 0);
            var b = new EventBook { Events = { E(14, 0, 0, new EventPage { Trigger = EventTrigger.Enter, Commands = {
                C("sprite", (int)SpriteId.Octorok, cx + 4, cy, 1), Var(60),
                C("sprite", (int)SpriteId.Octorok, cx - 4, cy, 0), C("sprite", (int)SpriteId.Octorok, cx, cy + 4, 0),
                new EventCommand { Op = "if", N = new[] { 15, 2, 0, 0 } }, Var(61), C("end"),
                C("waitenemies"), Var(62),
                new EventCommand { Op = "if", N = new[] { 15, 1, 0, 0 } }, C("else"), Var(63), C("end") } }) } };
            foreach (var n in new[] { 60, 61, 62, 63 }) r.SetVariable(n, 0);
            Play(b);
            Frames(30);
            int first = Game.Actors.Enemies.Alive.Count(), v60 = r.Variable(60);
            foreach (var e in Game.Actors.Enemies.Alive.ToList()) { e.Kill(); break; }
            Frames(30);
            int second = Game.Actors.Enemies.Alive.Count(), v61 = r.Variable(61), v62 = r.Variable(62);
            foreach (var e in Game.Actors.Enemies.Alive.ToList()) e.Kill();
            for (int f = 0; f < 120 && r.Busy; f++) Frame(Buttons.None);
            res.Add(("an enemy shown, the event waiting until it is beaten", first == 1 && v60 == 0 && r.Variable(60) == 1, $"enemies {first}, variable before {v60}, after {r.Variable(60)}"));
            res.Add(("two more: the branch on enemies left, then waiting until all are beaten", second == 2 && v61 == 1 && v62 == 0 && r.Variable(62) == 1 && r.Variable(63) == 1,
                $"enemies {second}, variables {v61},{v62} -> {r.Variable(61)},{r.Variable(62)},{r.Variable(63)}"));
        }
        // ---------------------------------------------------------------- conditions, the timer, a button, a number
        {
            PutLink(24, 24);
            (cx, cy) = MapEventRunner.LinkCell("area:2C");
            EventCommand Var(int n) => C("variable", n, n, 0, 0, 1, 0);
            EventCommand If(params int[] a) => new() { Op = "if", N = a.Concat(new int[5]).Take(5).ToArray() };
            var link = Game.Link;
            byte shield = link_shield_type;
            int bombs = link.Bombs;
            link_shield_type = 2; link.Bombs = 5;
            foreach (var n in Enumerable.Range(70, 20)) r.SetVariable(n, 0);
            r.SetVariable(70, 5); r.SetVariable(71, 5); r.SetVariable(76, 42);
            var b = new EventBook { Events = {
                E(15, 0, 0, new EventPage { Trigger = EventTrigger.Enter, Commands = {
                    If(1, 70, 0, 71, 1), Var(72), C("end"), If(1, 70, 3, 71, 1), C("else"), Var(84), C("end"),
                    If(18, 1, 2), Var(78), C("end"), If(18, 1, 3), C("else"), Var(79), C("end"),
                    If(19, 0, 5), Var(80), C("end"),
                    C("timer", 0, 2), C("wait", 70), If(20, 16, 2), Var(81), C("end"), If(17, 0, 1), Var(73), C("end"), C("timer", 1), If(17, 1, 0), C("else"), Var(74), C("end"),
                    C("waitkey", 75, 0), C("inputnumber", 76, 3), C("wait", 5), If(16, 7), Var(77), C("end") } }),
                E(16, cx + 3, cy, new EventPage { Sprite = (int)SpriteId.Elder, GameBehavior = false, Move = EventMove.Route, Route = new() { "Face left", "Wait 600" } }) } };
            Play(b);
            Frames(80);
            int seconds = -2;
            for (int f = 0; f < 30 && r.Variable(73) == 0; f++) Frame(Buttons.None);
            seconds = r.TimerSeconds;
            Frames(10);
            Frame(Buttons.B); Frame(Buttons.None); Frame(Buttons.None);
            // the number: 042, the first digit up (142), two right, the last down (141), A
            foreach (var bt in new[] { Buttons.Up, Buttons.Right, Buttons.Right, Buttons.Down, Buttons.A }) { Frame(bt); Frame(Buttons.None); }
            for (int f = 0; f < 10; f++) Frame(Buttons.X);
            for (int f = 0; f < 20 && r.Busy; f++) Frame(Buttons.None);
            var v = Enumerable.Range(70, 15).ToDictionary(n => n, n => r.Variable(n));
            res.Add(("a variable compared with another (=, then > not)", v[72] == 1 && v[84] == 1, $"{v[72]},{v[84]}"));
            res.Add(("Link's equipment (shield 2: at least 2, not 3), his bombs", v[78] == 1 && v[79] == 1 && v[80] == 1, $"{v[78]},{v[79]},{v[80]}"));
            res.Add(("an event faces left (its route)", v[81] == 1, $"{v[81]}, facing {r.FacingOf(16)}"));
            res.Add(("the timer: counted down while Link plays, at most 1 s left, stopped", v[73] == 1 && v[74] == 1 && r.TimerSeconds == -1, $"{v[73]},{v[74]}, seconds {seconds}"));
            res.Add(("Wait for a button: B pressed, its number (6) kept", v[75] == 6, $"{v[75]}"));
            res.Add(("Input a number: 042 made 141 with the buttons", v[76] == 141, $"{v[76]}"));
            res.Add(("a branch on a button held (X)", v[77] == 1, $"{v[77]}"));
            link_shield_type = shield; link.Bombs = bombs;
        }
        // ---------------------------------------------------------------- tint, shake, weather, a balloon, looks
        {
            PutLink(24, 24);
            (cx, cy) = MapEventRunner.LinkCell("area:2C");
            EventCommand Var(int n) => C("variable", n, n, 0, 0, 1, 0);
            foreach (var n in Enumerable.Range(90, 10)) r.SetVariable(n, 0);
            // Link's look, a .zspr of the game data's looks
            string looks = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(Triforge.ZeldaGame.GameFolders.AssetsFile)) ?? "", GameDatabase.PicturesFolder, "looks");
            Directory.CreateDirectory(looks);
            var o = Game.Graphics.Link.Original;
            var red = (byte[])o.Palette.Clone();
            red[2] ^= 0x1f; red[3] ^= 0x7c;
            new LinkSprite(o.Sheet, red) { Name = "Play6" }.SaveZspr(Path.Combine(looks, "play6.zspr"));
            Directory.CreateDirectory(Path.Combine(looks, "..", "pictures"));
            Triforge.Editor.Controls.Png.Write(Path.Combine(looks, "..", "pictures", "play6.png"), Enumerable.Repeat(0xff2020d0u, 16 * 8).ToArray(), 16, 8);
            var b = new EventBook { Events = {
                E(17, 0, 0, new EventPage { Trigger = EventTrigger.Enter, Commands = {
                    C("tint", 50, 100, 100, 40, 10, 1), Var(90),
                    C("shake", 40, 0), C("wait", 5), Var(91), C("wait", 50), Var(92),
                    C("weather", 2, 7), Var(93),
                    C("balloon", 0, 3, 1), Var(94),
                    C("look", 18, (int)SpriteId.Elder + 1), Var(95),
                    new EventCommand { Op = "look", N = new[] { 0, 0 }, T = "play6.zspr" }, Var(96),
                    new EventCommand { Op = "picture", N = new[] { 1, 100, 50, 0, 100, 200 }, T = "play6.png" }, Var(97),
                    C("movepicture", 1, 150, 50, 50, 200, 20, 1), Var(98), C("wait", 2), C("erasepicture", 1),
                    C("tint", 100, 100, 100, 100, 1, 1), C("weather", 0, 1) } }),
                E(18, cx + 3, cy, new EventPage { Sprite = (int)SpriteId.Elder, GameBehavior = false }) } };
            Play(b);
            (float X, float Y, float Opacity, float Zoom)? pic1 = null, pic2 = null; bool midway = false;
            float red50 = -1, sat = -1; bool shook = false, ballooned = false, snowed = false; int look18 = -1; byte[] linkPal = null;
            for (int f = 0; f < 400 && r.Busy; f++)
            {
                Frame(Buttons.None);
                if (r.Variable(90) == 1 && red50 < 0) { red50 = Game.Graphics.Grade.Red; sat = Game.Graphics.Grade.Saturation; }
                if (r.Variable(91) == 1 && r.Variable(92) == 0 && (bg1_x_offset != 0 || bg1_y_offset != 0)) shook = true;
                if (r.Variable(93) == 1 && r.Variable(94) == 0) { snowed |= Game.Graphics.Sky.Fall == Precipitation.Snow; ballooned |= r.BalloonShown(0); }
                if (r.Variable(95) == 1 && look18 < 0) look18 = EventActorType.LookOf(r.LookOf(18));
                if (r.Variable(96) == 1 && linkPal == null) linkPal = (byte[])Game.Graphics.Link.Current.Palette.Clone();
                if (r.Variable(97) == 1 && pic1 == null) pic1 = r.PictureNow(1);
                if (r.Variable(97) == 1 && r.Variable(98) == 0 && r.PictureNow(1) is { } m && m.X > 110 && m.X < 140) midway = true;
                if (r.Variable(98) == 1 && pic2 == null) pic2 = r.PictureNow(1);
            }
            res.Add(("the screen tinted (red 50 %, saturation 40 %), waited", Math.Abs(red50 - 0.5f) < 0.01f && Math.Abs(sat - 0.4f) < 0.01f, $"red {red50}, saturation {sat}"));
            res.Add(("the screen shaken by the game's tremor, then still", shook && bg1_x_offset == 0 && bg1_y_offset == 0, $"shook {shook}"));
            res.Add(("snow falling, a heart over Link until done", snowed && ballooned && r.Variable(94) == 1, $"snow {snowed}, balloon {ballooned}"));
            res.Add(("a picture shown, moved and faded little by little, erased", pic1 is { X: 100, Y: 50, Zoom: 200 } && pic2 is { } q && Math.Abs(q.X - 150) < 0.01 && Math.Abs(q.Opacity - 50) < 0.01 && midway && r.PictureNow(1) == null,
                $"{pic1} -> {pic2}, midway {midway}"));
            res.Add(("an event drawn as another sprite", look18 == (int)SpriteId.Elder + 1, $"look {look18}"));
            res.Add(("Link's look from a .zspr of the game data", linkPal != null && linkPal.SequenceEqual(red), linkPal == null ? "none" : "other palette"));
            r.Reset();
            res.Add(("out of play: the tint, the weather and Link's look back as they were", Game.Graphics.Grade.Red == 1f && Game.Graphics.Sky.Fall == Precipitation.None && Game.Graphics.Link.Current.Palette.SequenceEqual(o.Palette),
                $"red {Game.Graphics.Grade.Red}, fall {Game.Graphics.Sky.Fall}"));
        }
        // ---------------------------------------------------------------- Call event: another's page 2, then the page at work; a quick chest opened
        {
            var (lx, ly) = PutLink(24, 24);
            foreach (var n in Enumerable.Range(120, 3)) r.SetVariable(n, 0);
            var other = E(22, 60, 60, new EventPage { Commands = { C("variable", 121, 121, 0, 0, 5, 0) } }, new EventPage { Switch1 = 999, Commands = { C("variable", 122, 122, 0, 0, 7, 0) } });
            var chest = new ScriptEvent { Id = 23, Map = "area:2C", X = lx, Y = ly - 1 };
            MainWindow.MakeQuick(chest, "chest", false, 0x2c);
            var b = new EventBook { Events = { E(21, 0, 0, new EventPage { Trigger = EventTrigger.Enter, Commands = { C("callevent", 22, 2), C("callevent", 22, 0), C("variable", 120, 120, 0, 0, 1, 0), C("selfswitch", 0, 1) } }, new EventPage { SelfSwitch = "A" }), other, chest } };
            Play(b);
            for (int f = 0; f < 30 && r.Variable(120) == 0; f++) Frame(Buttons.None);
            res.Add(("Call event: another's page 2 (its switch off), then the page at work", r.Variable(121) == 5 && r.Variable(122) == 7, $"{r.Variable(121)}, {r.Variable(122)}"));
            for (int f = 0; f < 6; f++) Frame(Buttons.Up);
            for (int f = 0; f < 400 && !r.SelfSwitch("area:2C", 23, 0); f++) Frame(f % 20 < 2 ? Buttons.A : Buttons.None);
            for (int f = 0; f < 300 && main_module_index != 9; f++) Frame(f % 20 < 2 ? Buttons.A : Buttons.None);
            res.Add(("the quick chest: A facing it, the item held up, its self switch A on", r.SelfSwitch("area:2C", 23, 0) && main_module_index == 9, $"switch {r.SelfSwitch("area:2C", 23, 0)}, module {main_module_index}"));
        }

        // ---------------------------------------------------------------- a variable's number in a text
        {
            PutLink(24, 24);
            r.SetVariable(130, 42);
            string filled = r.FillText("You have [Var 130] rupees, [Var 131] keys.");
            var b = new EventBook { Events = { E(24, 0, 0, new EventPage { Trigger = EventTrigger.Enter, Commands = { C("selfswitch", 0, 1), new EventCommand { Op = "text", T = "You have [Var 130] rupees." }, C("variable", 132, 132, 0, 0, 1, 0) } }, new EventPage { SelfSwitch = "A" }) } };
            r.SetVariable(132, 0);
            Play(b);
            bool boxShown = false;
            for (int f = 0; f < 400 && r.Variable(132) == 0; f++) { if (main_module_index == 0x0e) boxShown = true; Frame(f % 20 < 2 ? Buttons.A : Buttons.None); }
            res.Add(("[Var 130] in a text: its number shown (42), the box read and closed", filled == "You have 42 rupees, 0 keys." && boxShown && r.Variable(132) == 1, $"\"{filled}\", box {boxShown}"));
        }

        // ---------------------------------------------------------------- the music: half, full, memorized, resumed
        {
            PutLink(24, 24);
            EventCommand Var(int n) => C("variable", n, n, 0, 0, 1, 0);
            foreach (var n in Enumerable.Range(110, 4)) r.SetVariable(n, 0);
            var b = new EventBook { Events = { E(20, 0, 0, new EventPage { Trigger = EventTrigger.Enter, Commands = {
                C("selfswitch", 0, 1), C("music", (int)MusicTrack.Kakariko), C("wait", 4), C("memorizemusic"), C("musicvolume", 1), C("wait", 4), Var(110),
                C("musicvolume", 0), C("wait", 4), Var(111), C("music", (int)MusicTrack.LostWoods), C("wait", 4), Var(112), C("resumemusic"), C("wait", 4), Var(113) } }, new EventPage { SelfSwitch = "A" }) } };
            Play(b);
            var heard = new int[4];
            for (int f = 0; f < 200 && r.Variable(113) == 0; f++)
            {
                Frame(Buttons.None);
                for (int i = 0; i < 4; i++) if (r.Variable(110 + i) == 1 && heard[i] == 0) heard[i] = (int)GameSound.Instance.LastMusic;
            }
            res.Add(("the music at half, then full; another; the one memorized back", heard[0] == (int)MusicTrack.LowerVolume && heard[1] == (int)MusicTrack.FullVolume && heard[2] == (int)MusicTrack.LostWoods && heard[3] == (int)MusicTrack.Kakariko,
                string.Join(", ", heard.Select(h => ((MusicTrack)h).ToString()))));
        }

        // ---------------------------------------------------------------- Transfer: into a room's tile, room to room, out again
        {
            PutLink(24, 24);
            EventCommand Var(int n) => C("variable", n, n, 0, 0, 1, 0);
            foreach (var n in Enumerable.Range(100, 4)) r.SetVariable(n, 0);
            var b = new EventBook { Events = { E(19, 0, 0, new EventPage { Trigger = EventTrigger.Enter, Commands = {
                C("selfswitch", 0, 1), C("transfer", 2, 0x104, 5, 9, 3, 1), Var(100),
                C("transfer", 2, 0x12, 15, 20, 2, 0), Var(101),
                C("transfer", 0, 0x2c, 20, 20, 2, 1), Var(102) } }, new EventPage { SelfSwitch = "A" }) } };
            byte story = sram_progress_indicator;
            sram_progress_indicator = 2;   // (the game puts Link at an entrance's place once its story has begun)
            Play(b);
            float darkest = 1f;
            (string Map, int X, int Y, int Facing, float Fade)? a1 = null, a2 = null, a3 = null;
            for (int f = 0; f < 2400 && r.Variable(102) == 0; f++)
            {
                Frame(main_module_index == 0x0e && submodule_index == 2 && f % 16 < 2 ? Buttons.A : Buttons.None);
                darkest = Math.Min(darkest, Game.Graphics.Grade.Fade);
                (string, int, int, int, float) Now() { string m = MapEventRunner.MapNow(); var (x, y) = MapEventRunner.LinkCell(m ?? "area:2C"); return (m, x, y, link_direction_facing, Game.Graphics.Grade.Fade); }
                if (r.Variable(100) == 1 && a1 == null) a1 = Now();
                if (r.Variable(101) == 1 && a2 == null) a2 = Now();
            }
            Frames(2);
            { string m = MapEventRunner.MapNow(); var (x, y) = MapEventRunner.LinkCell(m ?? "area:2C"); a3 = (m, x, y, link_direction_facing, Game.Graphics.Grade.Fade); }
            sram_progress_indicator = story;
            res.Add(("Transfer into Link's house on tile (5, 9), facing left, the screen faded out and back", a1 is { Map: "room:104", X: 5, Y: 9, Facing: 4, Fade: 1f } && darkest < 0.05f, $"{a1}, darkest {darkest}"));
            res.Add(("then room to room (the sanctuary's tile (15, 20)), facing down", a2 is { Map: "room:012", X: 15, Y: 20, Facing: 2 }, $"{a2}"));
            res.Add(("then out to an area's tile (20, 20), faded", a3 is { Map: "area:2C", X: 20, Y: 20, Facing: 2, Fade: 1f }, $"{a3}"));
        }
        // ---------------------------------------------------------------- a small quest, played through, saved, loaded again
        // A person asks a question (Yes: he steps aside, gives the lamp); an enemy comes, the quest waits until it is
        // beaten; a scene: the screen fades, a text, back; a door opens into Link's house. The game file saved as the
        // game saves it (its SRAM, the events' data), everything forgotten, the file loaded: what the quest did is kept.
        {
            var (lx, ly) = PutLink(24, 24);
            foreach (var e in Game.Actors.Enemies.Alive.ToList()) e.Remove();
            // the enemies (not the events' figures)
            List<Triforge.Api.Sprite> Foes() => Game.Actors.Enemies.Alive.OfType<Triforge.Api.Sprite>().Where(x => x.ModType != EventActorType.Instance).ToList();
            foreach (int n in new[] { 201, 202, 203 }) r.SetSwitch(n, false);
            r.SetVariable(209, 0);
            byte torch = link_item_torch, story = sram_progress_indicator;
            link_item_torch = 0;
            EventCommand On(int n) => C("switch", n, n, 1);
            var person = E(40, lx, ly - 1,
                Figure(EventTrigger.Action, new EventCommand { Op = "choices", T = "Will you help me?\nYes\nNo" }, C("when", 0), Route(-1, 1, "Right"), On(201), C("item", (int)ReceiptId.Lamp), C("when", 1), C("end")),
                new EventPage { Switch1 = 201, Trigger = EventTrigger.Action, Sprite = (int)SpriteId.Elder, Commands = { C("variable", 209, 209, 0, 0, 1, 0) } });
            var enemy = E(41, 0, 0, new EventPage { Switch1 = 201, Trigger = EventTrigger.Autorun, Commands = { C("sprite", (int)SpriteId.Octorok, lx + 4, ly, 1), C("waitenemies"), On(202), C("selfswitch", 0, 1) } }, new EventPage { SelfSwitch = "A" });
            var scene = E(42, 0, 0, new EventPage { Switch1 = 202, Trigger = EventTrigger.Autorun, Commands = { C("fade", 0, 30), C("wait", 10), new EventCommand { Op = "text", T = "The way is open." }, C("fade", 1, 30), On(203), C("selfswitch", 0, 1) } }, new EventPage { SelfSwitch = "A" });
            var door = E(43, lx - 2, ly, new EventPage { Switch1 = 203, Trigger = EventTrigger.Touch, Commands = { C("transfer", 2, 0x104, 5, 9, 2, 1) } });
            var quest = new EventBook { Events = { person, enemy, scene, door } };
            Play(quest);
            int wx = r.LookOf(40)?.X ?? 0;
            for (int f = 0; f < 6; f++) Frame(Buttons.Up);
            bool asked = false;
            // A: the question answered (its first answer), then the lamp's message read
            for (int f = 0; f < 1200 && !(r.Switch(201) && link_item_torch != 0 && WorldRegistry.Instance.IsPlaying && f > 60 && !r.Busy); f++)
            {
                if (main_module_index == 0x0e) asked = true;
                Frame(f % 20 < 2 && (!r.Switch(201) || main_module_index == 0x0e) ? Buttons.A : Buttons.None);
            }
            var walker = r.LookOf(40);
            bool walked = walker != null && walker.X == wx + 16, lamp = link_item_torch != 0;
            int seen = 0;
            for (int f = 0; f < 200 && seen == 0; f++) { Frame(Buttons.None); seen = Foes().Count; }
            Frames(20);
            bool waiting = !r.Switch(202);
            foreach (var e in Foes()) e.Kill();
            float darkest = 1f;
            for (int f = 0; f < 900 && !r.Switch(203); f++) { Frame(main_module_index == 0x0e && f % 20 < 2 ? Buttons.A : Buttons.None); darkest = Math.Min(darkest, Game.Graphics.Grade.Fade); }
            Frames(40);
            float back = Game.Graphics.Grade.Fade;
            sram_progress_indicator = 2;   // (the game puts Link at an entrance's place once its story has begun)
            for (int f = 0; f < 600 && MapEventRunner.MapNow() != "room:104"; f++) Frame(f < 40 ? Buttons.Left : Buttons.None);
            for (int f = 0; f < 300 && (r.Busy || Game.Graphics.Grade.Fade < 1f); f++) Frame(Buttons.None);
            string inside = MapEventRunner.MapNow();
            res.Add(("quest: a person asks (Yes), steps aside, gives the lamp", asked && walked && lamp && r.Switch(201), $"asked {asked}, walked {(walker?.X ?? 0) - wx}, lamp {lamp}"));
            res.Add(("quest: an enemy comes, the quest waits until it is beaten; a scene faded out and back, its text read", seen == 1 && waiting && r.Switch(202) && darkest < 0.05f && back == 1f && r.Switch(203),
                $"enemies {seen}, waited {waiting}, darkest {darkest}, then {back}"));
            res.Add(("quest: the door opened into Link's house", inside == "room:104", inside));
            sram_progress_indicator = story;   // (the area's soldiers come at step 2: not in what follows)

            // the game file saved as the game saves it, into a profile of the test's own
            string profile = GameFolders.Profile;
            GameFolders.PlayProfile(Path.Combine(folder, "quest_profile"));
            ushort file = srm_var1;
            srm_var1 = 2;   // game file 1
            Triforge.ZeldaGame.Messaging.SaveGameFile();
            ModLoader.EventsFileData.Save(1);   // (what the game's hooks do when it saves: the events' data with the file)
            // everything forgotten (another start), then the file loaded as the file select loads it
            ModLoader.EventsFileData.Open(1, true);
            link_item_torch = 0;
            Array.Clear(ZeldaRtl.Env.sram);
            bool forgot = !r.Switch(201) && !r.SelfSwitch("area:2C", 41, 0);
            ZeldaRtl.ZeldaReadSram();
            Ram.g_ram[0] = 0; Ram.g_ram[1] = 0;   // file 1's place in the SRAM
            Triforge.ZeldaGame.Messaging.CopySaveToWRAM();
            ModLoader.EventsFileData.Open(1, false);
            bool kept = r.Switch(201) && r.Switch(202) && r.Switch(203) && r.SelfSwitch("area:2C", 41, 0) && r.SelfSwitch("area:2C", 42, 0) && link_item_torch != 0;
            res.Add(("quest saved, forgotten, loaded: its switches, its self switches and the lamp kept", forgot && kept,
                $"forgot {forgot}; switches {r.Switch(201)},{r.Switch(202)},{r.Switch(203)}, self {r.SelfSwitch("area:2C", 41, 0)},{r.SelfSwitch("area:2C", 42, 0)}, lamp {link_item_torch}"));
            // back in the area: the person's second page, no enemy again, no scene again
            (lx, ly) = PutLink(24, 24);
            foreach (var e in Game.Actors.Enemies.Alive.ToList()) e.Remove();
            Play(quest);
            var again = r.LookOf(40);
            for (int f = 0; f < 6; f++) Frame(Buttons.Up);
            Frames(30);
            int enemiesAgain = Foes().Count;
            bool sceneAgain = r.Busy;
            for (int f = 0; f < 300 && r.Variable(209) == 0; f++) Frame(f % 20 < 2 ? Buttons.A : Buttons.None);
            res.Add(("after loading: the person on his second page (he talks of nothing else), the enemy and the scene not again", r.Variable(209) == 1 && enemiesAgain == 0 && !sceneAgain && again != null,
                $"variable 209 {r.Variable(209)}, enemies {enemiesAgain}, busy {sceneAgain}"));
            srm_var1 = file;
            GameFolders.PlayProfile(profile);
            link_item_torch = torch;
            sram_progress_indicator = story;
        }
        r.Reset();
        return res;
    }
}
