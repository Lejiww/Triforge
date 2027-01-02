using Triforge.Api;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using Triforge.Editor.Views;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor;

/// <summary>
/// The GD Editor video (<c>--film &lt;folder&gt; --assets &lt;data&gt; --gd PART</c>): the editor driven by the hand on its
/// real windows, a part of the video at a time. <c>--gd explore</c>: no film, every window's controls written to
/// film.txt (what the parts click), with pictures.
/// </summary>
internal static partial class SelfTest
{
    private static void FilmGd(MainWindow w, Hand h, string part, string folder, Action<string> Log)
    {
        if (part == "explore") { FilmExplore(w, h, folder, Log); return; }
        if (part == "explore2") { FilmExplore2(w, h, folder, Log); return; }
        if (part == "explore3") { FilmExplore3(w, h, folder, Log, EditLayer.Lower); FilmExplore3(w, h, folder, Log, EditLayer.Upper); return; }
        if (part == "editor") { FilmGdEditor(w, h, folder, Log); return; }
        if (part == "real") { FilmGdReal(w, h, Log); return; }
        if (part == "trailer") { FilmGdTrailer(w, h, folder, Log); return; }
        throw new Exception("no part " + part);
    }

    private static void Dump(Visual root, string title, Action<string> Log)
    {
        Log($"==== {title}");
        foreach (var c in root.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyVisible))
        {
            string tip = ToolTip.GetTip(c) as string;
            string s = c switch
            {
                MenuItem m => "MenuItem: " + m.Header,
                CheckBox cb => "CheckBox: " + (cb.Content as string ?? Txt(cb)),
                RadioButton rb => "Radio: " + (rb.Content as string ?? Txt(rb)),
                ToggleButton tb => "Toggle: " + Txt(tb),
                Button b => "Button: " + Txt(b),
                ComboBox cbx => $"Combo: [{cbx.SelectedItem}] of {cbx.ItemCount}",
                TextBox t => $"TextBox: '{t.Text}' ({t.Watermark})",
                ListBox l => $"ListBox: {l.ItemCount} items, font {l.FontFamily.Name}",
                TabItem ti => "Tab: " + ti.Header,
                Controls.PixelGrid g => $"PixelGrid {g.Bounds.Width:0}x{g.Bounds.Height:0}",
                TextBlock tb2 when tb2.FontWeight >= Avalonia.Media.FontWeight.SemiBold || tb2.Classes.Contains("title") => "Title: " + tb2.Text,
                _ => null,
            };
            if (s == null && tip == null) continue;
            var at = c.TranslatePoint(default, (Visual)TopLevel.GetTopLevel(c) ?? root);
            Log($"  {s ?? c.GetType().Name}{(tip != null ? "  tip: " + tip.Split('\n')[0] : "")}  @{at?.X:0},{at?.Y:0} {c.Bounds.Width:0}x{c.Bounds.Height:0}");
        }
    }

    private static void FilmExplore(MainWindow w, Hand h, string folder, Action<string> Log)
    {
        void Pic(Window win, string n) => Snap(win, Path.Combine(folder, "x_" + n + ".png"));
        h.Settle(1500);
        Pic(w, "main");
        Dump(w, "main window", Log);
        Log("maps: " + string.Join(", ", w.Maps.Select(m => m.Name)) + " open " + w.OpenNode?.Name);
        // the upper layer's palette
        w.SetLayer(EditLayer.Upper); h.Settle(500); Pic(w, "upper"); Dump(w, "upper layer", Log);
        // the event layer and a new event
        w.SetLayer(EditLayer.Events); h.Settle(500); Pic(w, "events"); Dump(w, "events layer", Log);
        w.MapGrid.TestDoubleClick(new PixelPoint(10, 10));
        var ev = h.Dialog<EventWindow>();
        Pic(ev, "event"); Dump(ev, "event window", Log);
        var ins = ev.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => Txt(b).StartsWith("Insert"));
        if (ins != null)
        {
            ins.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            var pick = h.Dialog<EventWindow>();
            Pic(pick, "commands"); Dump(pick, "commands window", Log);
            pick.Close(); h.Settle(300);
        }
        ev.Close(); h.Settle(500);
        // the right button menu on an empty tile
        w.MapGrid.TestButton(MouseButton.Right, new PixelPoint(12, 12), KeyModifiers.Control); w.MapGrid.TestUp(new PixelPoint(12, 12)); h.Settle(300);
        Log("menu: " + string.Join(" | ", w.LastMenu));
        // the common events, the database
        _ = w.EditCommonEvents();
        var ce = h.Dialog<Window>();
        Pic(ce, "common"); Dump(ce, "common events: " + ce.GetType().Name, Log);
        ce.Close(); h.Settle(500);
        _ = w.EditDatabase();
        var db = h.Dialog<DatabaseWindow>();
        Pic(db, "database"); Dump(db, "database", Log);
        db.Close(); h.Settle(500);
        // the top menus
        foreach (var m in w.GetVisualDescendants().OfType<Menu>().SelectMany(m => m.Items.OfType<MenuItem>()))
            Log($"menu {m.Header}: " + string.Join(" | ", m.Items.OfType<MenuItem>().Select(i => i.Header)));
    }

    private static void FilmExplore2(MainWindow w, Hand h, string folder, Action<string> Log)
    {
        void Pic(Window win, string n) => Snap(win, Path.Combine(folder, "x_" + n + ".png"));
        h.Settle(1500);
        w.SetLayer(EditLayer.Events); h.Settle(500);
        w.MapGrid.TestDoubleClick(new PixelPoint(10, 10));
        var ev = h.Dialog<EventWindow>();
        var graphic = ev.GetVisualDescendants().OfType<ComboBox>().First(c => (c.SelectedItem as string ?? "").StartsWith("(none"));
        Log("graphics: " + string.Join(" | ", ((System.Collections.IEnumerable)graphic.ItemsSource).Cast<object>()));
        var trig = ev.GetVisualDescendants().OfType<ComboBox>().First(c => (c.SelectedItem as string ?? "") == "Action button");
        Log("triggers: " + string.Join(" | ", ((System.Collections.IEnumerable)trig.ItemsSource).Cast<object>()));
        foreach (var cmd in new[] { "Show text", "Give an item", "Control self switch", "Control switches", "Play a sound" })
        {
            ev.GetVisualDescendants().OfType<Button>().First(b => Txt(b).StartsWith("Insert")).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            var pick = h.Dialog<EventWindow>();
            var list = pick.GetVisualDescendants().OfType<ListBox>().First();
            var items = list.GetVisualDescendants().OfType<ListBoxItem>().ToList();
            Log("command items: " + string.Join(" | ", items.Select(i => i.Content is string s ? s : Txt(i))));
            var it = items.FirstOrDefault(i => (i.Content is string s ? s : Txt(i)).StartsWith(cmd));
            if (it == null) { Log("no " + cmd); pick.Close(); h.Settle(200); continue; }
            list.SelectedItem = it.DataContext ?? it.Content; if (list.SelectedItem == null) list.SelectedIndex = items.IndexOf(it);
            h.Settle(500);
            Pic(pick, "cmd_" + cmd.Replace(' ', '_')); Dump(pick, "settings of " + cmd, Log);
            pick.Close(); h.Settle(300);
        }
        ev.Close(); h.Settle(300);
        _ = w.EditCommonEvents();
        var ce = h.Dialog<EventWindow>();
        ce.GetVisualDescendants().OfType<Button>().First(b => Txt(b) == "New").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        h.Settle(500);
        Pic(ce, "common_new"); Dump(ce, "common event new", Log);
    }

    private static void FilmExplore3(MainWindow w, Hand h, string folder, Action<string> Log, EditLayer layer)
    {
        w.SetLayer(layer); h.Settle(800);
        int k = 0;
        foreach (var g in w.GetVisualDescendants().OfType<Controls.PixelGrid>().Where(g => g != w.MapGrid))
        {
            var title = (g.Parent as Control)?.Parent is Panel p ? p.Children.OfType<TextBlock>().LastOrDefault(t => p.Children.IndexOf(t) < p.Children.IndexOf((Control)g.Parent))?.Text : "?";
            var size = new PixelSize((int)Math.Max(1, g.Bounds.Width), (int)Math.Max(1, g.Bounds.Height));
            using var rt = new Avalonia.Media.Imaging.RenderTargetBitmap(size);
            g.Measure(g.Bounds.Size); g.Arrange(new Rect(g.Bounds.Size));
            rt.Render(g);
            string f = Path.Combine(folder, $"chip_{layer}_{k:00}.png");
            rt.Save(f);
            Log($"chip {layer} {k}: {title} {g.Bounds.Width:0}x{g.Bounds.Height:0} -> {Path.GetFileName(f)}");
            k++;
        }
    }

    // ======================================================================== the video's editor part (beats 5-14, 16, 17)

    private static Control TipOf(Hand h, Visual root, string start) => h.Find<Control>(root, c => ToolTip.GetTip(c) is string s && s.StartsWith(start));

    private static List<Controls.PixelGrid> Chips(MainWindow w) => w.GetVisualDescendants().OfType<Controls.PixelGrid>().Where(g => g != w.MapGrid && g.IsEffectivelyVisible).ToList();

    private static IEnumerable<(int, int)> Line((int X, int Y) a, (int X, int Y) b)
    {
        int n = Math.Max(Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));
        for (int i = 0; i <= n; i++) yield return (a.X + (b.X - a.X) * i / Math.Max(1, n), a.Y + (b.Y - a.Y) * i / Math.Max(1, n));
    }

    /// <summary>A rectangle of the chipset dragged: the brush.</summary>
    private static void ChipRect(Hand h, Controls.PixelGrid g, int x0, int y0, int x1, int y1, string mark)
    {
        if (x0 == x1 && y0 == y1) { h.ClickCell(g, x0, y0, mark, 0.5); return; }
        h.DragCells(g, Line((x0, y0), (x1, y1)), mark, 0.5);
    }

    private static ListBoxItem CommandItem(Hand h, Window pick, string name)
        => h.Find<ListBoxItem>(pick, i => (i.Content is string s ? s : Txt(i)).Trim() == name);

    /// <summary>A command inserted: Insert..., its name searched, chosen, its settings, OK.</summary>
    private static void AddCommand(Hand h, EventWindow ev, string search, string name, Action<EventWindow> settings, Action<string> Log, bool browse = false)
    {
        h.Click(h.Find<Button>(ev, b => Txt(b).StartsWith("Insert")), "insert " + name, 0.6);
        var pick = h.Dialog<EventWindow>();
        if (browse && pick.GetVisualDescendants().OfType<ListBox>().FirstOrDefault(l => l.IsEffectivelyVisible) is { } list
            && list.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault() is { } sv)
        {
            h.MoveAt(list, new Point(list.Bounds.Width * 0.45, list.Bounds.Height * 0.55), 0.6);
            double end = Math.Max(0, sv.Extent.Height - sv.Viewport.Height);
            h.ScrollSmooth(sv, end * 0.35); h.Hold(1.6);
            h.ScrollSmooth(sv, end * 0.7); h.Hold(1.6);
            h.ScrollSmooth(sv, end); h.Hold(1.8);
            h.ScrollSmooth(sv, 0); h.Hold(0.4);
        }
        h.Click(h.Find<TextBox>(pick, t => t.Watermark as string == "Search a command"), "search " + name, 0.2);
        h.Type(search); h.Hold(0.3);
        h.Click(CommandItem(h, pick, name), "command " + name, 0.6);
        Dump(pick, "settings of " + name, Log);
        settings?.Invoke(pick);
        h.Click(h.Find<Button>(pick, b => Txt(b) == "OK"), "ok " + name, 0.8);
    }

    private static void FilmGdEditor(MainWindow w, Hand h, string folder, Action<string> Log)
    {
        var map = w.MapGrid;
        for (int i = 0; i < Math.Min(40, w.ObjectCount); i++) Log($"object {i}: {w.ObjectTitle(i)} {w.ObjectRect(i)}");
        // ---------------------------------------------------------------- 5. the window
        h.Mark("b5");
        h.Shot(); h.Hold(2.5);
        var chips = Chips(w);
        h.MoveAt(chips[0], new Point(60, 90), 1.2);           // the chipset
        h.MoveAt(chips[0], new Point(180, 300), 2.0);
        h.Move(h.Find<TextBlock>(w, t => t.Text == "Maps" && t.IsEffectivelyVisible)); h.Hold(1.0);
        h.Move(h.Find<TextBlock>(w, t => t.Text == "Field")); h.Hold(2.0);   // the map tree
        h.MoveAt(map, Cell2(map, 8, 6), 1.8);                 // the map
        h.MoveAt(map, Cell2(map, 22, 14), 2.2);
        h.Move(TipOf(h, w, "Select (S)")); h.Hold(0.8);      // the tools
        h.Move(TipOf(h, w, "Pencil")); h.Hold(0.6);
        h.Move(TipOf(h, w, "Fill (G)")); h.Hold(0.6);
        h.Move(TipOf(h, w, "Eraser")); h.Hold(1.0);
        h.Move(TipOf(h, w, "The ground layer")); h.Hold(1.6);   // the three layers
        h.Move(TipOf(h, w, "The upper layer")); h.Hold(1.6);
        h.Move(TipOf(h, w, "The events (F7)")); h.Hold(2.0);

        // ---------------------------------------------------------------- 6. the ground
        h.Mark("b6");
        h.Click(TipOf(h, w, "Rectangle"), "rectangle", 0.5);
        chips = Chips(w);
        ChipRect(h, chips[3], 1, 1, 1, 1, "dirt");               // a tile of dirt
        h.DragCells(map, Line((12, 21), (14, 13)).Concat(Line((14, 13), (14, 2))), "path", 0.8);
        h.Click(TipOf(h, w, "Ellipse"), "ellipse", 0.4);
        chips = Chips(w);
        ChipRect(h, chips[5], 2, 1, 2, 1, "water");
        h.DragCells(map, Line((3, 3), (9, 8)), "pond", 1.0);
        // one whole tree of the chipset (alone: not a group of trees cut from the game's maps), put four times with
        // the pencil, never over another
        h.Click(TipOf(h, w, "Pencil"), "pencil", 0.4);
        chips = Chips(w);
        int tree = Enumerable.Range(0, w.ObjectCount).Where(i => w.ObjectTitle(i).Contains("ree") && w.ObjectRect(i).Width >= 4)
            .OrderBy(i => Math.Abs(w.ObjectRect(i).Width - 5) + Math.Abs(w.ObjectRect(i).Height - 5)).First();
        var tr = w.ObjectRect(tree);
        Log($"tree: {w.ObjectTitle(tree)} {tr}");
        ChipRect(h, chips[0], tr.X, tr.Y, tr.Right - 1, tr.Bottom - 1, "tree");
        foreach (var (x, y, n) in new[] { (18, 1, 1), (24, 8, 2), (2, 13, 3), (19, 16, 4) })
            h.ClickCell(map, x, y, "tree " + n, 0.5);
        // the right button takes what is under it; a mistake, Ctrl+Z
        h.ClickCell(map, 14, 6, "take the path", 0.6, MouseButton.Right);
        h.ClickCell(map, 9, 16, "a stray tile", 0.8);
        h.Combo(Avalonia.Input.Key.Z, RawInputModifiers.Control, PhysicalKey.Z, "z", "undo");
        h.Hold(1.2);

        // ---------------------------------------------------------------- 7. the upper layer
        h.Mark("b7");
        h.Move(TipOf(h, w, "The upper layer")); h.Hold(0.6);
        h.KeyTap(w, Avalonia.Input.Key.F6, PhysicalKey.F6, "F6", "f6"); h.Hold(1.6);
        chips = Chips(w);
        // a whole tree drawn over Link, on the grass (its tiles carry their grass: never over the path): he walks under it
        ChipRect(h, chips[0], tr.X, tr.Y, tr.Right - 1, tr.Bottom - 1, "tree top");
        h.ClickCell(map, 7, 10, "over the path", 2.4);
        h.MoveAt(map, Cell2(map, 9, 12), 2.4);
        h.MoveAt(map, Cell2(map, 8, 14), 2.0);
        var pass = h.Find<Button>(w, b => Txt(b).Contains("Passage"));
        h.Move(pass); h.Hold(4.0);
        h.MoveAt(map, Cell2(map, 16, 8), 2.0);
        h.Click(TipOf(h, w, "The ground layer"), "lower again", 1.5);
        h.Click(TipOf(h, w, "The upper layer"), "upper again", 1.2);

        // ---------------------------------------------------------------- 8. a first event
        h.Mark("b8");
        h.KeyTap(w, Avalonia.Input.Key.F7, PhysicalKey.F7, "F7", "f7");
        h.Hold(0.8);
        h.DoubleCell(map, 17, 10, "new event", () => w.OwnedWindows.Any(o => o is EventWindow && o.IsVisible));
        var ev = h.Dialog<EventWindow>();
        h.Shot(1.0);
        h.Click(h.Find<TextBox>(ev, t => t.Text == "Event 1"), "name", 0.2);
        h.SelectAll(); h.Type("Old man"); h.Hold(0.4);
        h.Pick(h.Find<ComboBox>(ev, c => (c.SelectedItem as string ?? "").StartsWith("(none")), "Elder", "graphic");
        h.Move(h.Find<ComboBox>(ev, c => (c.SelectedItem as string ?? "") == "Action button")); h.Hold(1.2);
        AddCommand(h, ev, "text", "Show text", pick =>
        {
            var box = h.Find<TextBox>(pick, t => t.AcceptsReturn);
            h.Click(box, "text box", 0.2); h.SelectAll();
            h.Type("Ah, a visitor! It's dangerous"); h.Enter(); h.Type("out there. Take this lamp."); h.Hold(0.5);
        }, Log);
        AddCommand(h, ev, "give", "Give an item", pick =>
        {
            var box = pick.GetVisualDescendants().OfType<ComboBox>().Where(c => c.IsEffectivelyVisible).FirstOrDefault();
            if (box != null) h.Pick(box, "Lamp", "item");
        }, Log, browse: true);
        h.Hold(2.0);

        // ---------------------------------------------------------------- 9. a second page
        h.Mark("b9");
        AddCommand(h, ev, "self", "Control self switch", null, Log);
        h.Hold(1.0);
        h.Click(h.Find<Button>(ev, b => Txt(b) == "New page"), "new page", 1.0);
        h.Click(h.Find<CheckBox>(ev, c => (c.Content as string) == "Self switch"), "self switch condition", 1.0);
        h.Pick(h.Find<ComboBox>(ev, c => (c.SelectedItem as string ?? "").StartsWith("(none")), "Elder", "graphic 2");
        AddCommand(h, ev, "text", "Show text", pick =>
        {
            var box = h.Find<TextBox>(pick, t => t.AcceptsReturn);
            h.Click(box, "text box 2", 0.2); h.SelectAll();
            h.Type("Take good care of that lamp,"); h.Enter(); h.Type("young one."); h.Hold(0.5);
        }, Log);
        h.Click(h.Find<ToggleButton>(ev, t => Txt(t).Trim() == "1"), "page 1", 1.6);
        h.Click(h.Find<ToggleButton>(ev, t => Txt(t).Trim() == "2"), "page 2", 1.4);
        h.Click(h.Find<Button>(ev, b => Txt(b) == "OK"), "event ok", 1.5);

        // ---------------------------------------------------------------- 10. a quick event: a chest
        h.Mark("b10");
        h.ClickCell(map, 22, 12, "menu", 0.8, MouseButton.Right);
        h.Click(h.Find<MenuItem>(w.FilmMenu, m => (m.Header as string) == "Quick event"), "quick", 0.8);
        var chest = h.Find<MenuItem>(w.FilmMenu, m => (m.Header as string ?? "").Contains("hest"), false)
            ?? Hand_FindInPopups(h, w, m => (m.Header as string ?? "").Contains("hest"));
        h.Click(chest, "chest", 1.0);
        if (w.OwnedWindows.FirstOrDefault(o => o is EventWindow && o.IsVisible) is EventWindow cw)
        {
            h.Shot(2.0);
            h.Click(h.Find<Button>(cw, b => Txt(b) == "OK"), "chest ok", 1.0);
        }
        h.MoveAt(map, Cell2(map, 24, 14), 2.5);

        // ---------------------------------------------------------------- 11. where Link starts
        h.Mark("b11");
        h.ClickCell(map, 13, 18, "start menu", 1.0, MouseButton.Right);
        h.Click(h.Find<MenuItem>(w.FilmMenu, m => (m.Header as string) == "Set Link's start here"), "start here", 3.0);
        h.MoveAt(map, Cell2(map, 15, 19), 3.5);
        h.MoveAt(map, Cell2(map, 14, 18), 4.0);

        // ---------------------------------------------------------------- 12. Test play
        h.Mark("b12");
        h.Combo(Avalonia.Input.Key.S, RawInputModifiers.Control, PhysicalKey.S, "s", "save");
        h.Move(TipOf(h, w, "Play the game with your changes")); h.Hold(0.8);
        // the test made for real beside the filming copy of the game, not started: the game is filmed apart (hidden), with these arguments
        MainWindow.GameFolderOverride = Path.GetFullPath(Path.Combine(folder, "..", "..", "..", "..", "..", "tf_film"));
        w.TestStart = psi =>
        {
            File.WriteAllLines(Path.Combine(folder, "testplay_args.txt"), new[] { psi.FileName, psi.WorkingDirectory }.Concat(psi.ArgumentList));
            Log("test play: " + string.Join(" ", psi.ArgumentList));
        };
        h.KeyTap(w, Avalonia.Input.Key.F9, PhysicalKey.F9, "F9", "f9");
        h.Hold(2.0);

        // ---------------------------------------------------------------- 13. common events
        h.Mark("b13");
        h.Click(h.Find<MenuItem>(w, m => (m.Header as string) == "_Tools"), "tools menu", 0.6);
        h.Click(Hand_FindInPopups(h, w, m => (m.Header as string) == "Common events..."), "common events", 0.8);
        var ce = h.Dialog<EventWindow>();
        h.Click(h.Find<Button>(ce, b => Txt(b) == "New"), "new common", 0.8);
        Dump(ce, "common event", Log);
        var cname = ce.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(t => t.IsEffectivelyVisible);
        if (cname != null) { h.Click(cname, "common name", 0.2); h.SelectAll(); h.Type("Full heal"); h.Hold(0.4); }
        AddCommand(h, ce, "recover", "Recover all", null, Log);
        if (ce.GetVisualDescendants().OfType<ComboBox>().FirstOrDefault(c => c.IsEffectivelyVisible && (c.SelectedItem as string ?? "").StartsWith("Only when")) is { } trig)
        { h.Move(trig); h.Hold(2.5); }
        AddCommand(h, ce, "sound", "Play a sound", null, Log);
        h.Hold(1.5);
        h.Click(h.Find<Button>(ce, b => Txt(b) == "OK"), "common ok", 1.0);

        // ---------------------------------------------------------------- 14. the database
        h.Mark("b14");
        h.Move(TipOf(h, w, "The game's database")); h.Hold(0.5);
        h.KeyTap(w, Avalonia.Input.Key.F8, PhysicalKey.F8, "F8", "f8");
        var db = h.Dialog<DatabaseWindow>();
        db.Width = w.ClientSize.Width; db.Height = w.ClientSize.Height;
        h.Settle(400); h.Shot(2.0);
        foreach (var (tip, hold) in new[] { ("The game's enemies", 2.4), ("The dungeons' guardians", 2.6), ("Link's items", 2.6), ("What the shops sell", 2.4),
                                            ("The game's music tracks", 2.2), ("The pictures of the HUD", 2.4), ("Every message of the game", 2.4), ("Link's pictures", 2.6),
                                            ("Tiles of your own", 3.0) })
            h.Click(TipOf(h, db, tip), "db " + tip, hold);
        h.Click(TipOf(h, db, "Link's items"), "db items again", 1.0);
        var newItem = h.Find<Button>(db, b => Txt(b).StartsWith("New"), false);
        if (newItem != null) { h.Move(newItem); h.Hold(2.0); }
        h.Click(h.Find<Button>(db, b => Txt(b) == "Cancel"), "db closed", 1.0);

        // ---------------------------------------------------------------- 16. check my game
        h.Mark("b16");
        h.Click(h.Find<MenuItem>(w, m => (m.Header as string) == "_Tools"), "tools menu 2", 0.6);
        h.Click(Hand_FindInPopups(h, w, m => (m.Header as string) == "Check my game for problems..."), "check", 1.5);
        var check = w.OwnedWindows.LastOrDefault(o => o.IsVisible);
        if (check != null) { h.Settle(1500); h.Shot(3.0); Dump(check, "check my game", Log); h.MoveAt(check, new Point(300, 200), 4.0);
            if (check.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => Txt(b) == "Look again") is { } again) h.Click(again, "look again", 4.0); check.Close(); h.Settle(300); }
        h.Shot(0.5);

        // ---------------------------------------------------------------- 17. share my game (the file written without the system's window)
        h.Mark("b17");
        w.TestShareGamePath = Path.Combine(folder, "My Adventure.tfgame");
        h.Click(h.Find<MenuItem>(w, m => (m.Header as string) == "_File"), "file menu", 0.8);
        h.Move(Hand_FindInPopups(h, w, m => (m.Header as string) == "Share my game...")); h.Hold(0.8);
        h.Click(Hand_FindInPopups(h, w, m => (m.Header as string) == "Share my game..."), "share", 2.0);
        h.Settle(3000); h.Shot(2.5);
        Log("shared: " + File.Exists(w.TestShareGamePath));
        h.Mark("end");
    }

    // ======================================================================== the release trailer's editor part: the same
    // gestures as the video's, at a trailer's pace (a map painted, an event, a chest, Link's start, Test play, the database)

    private static void FilmGdTrailer(MainWindow w, Hand h, string folder, Action<string> Log)
    {
        var map = w.MapGrid;
        h.Mark("window");
        h.Shot(); h.Hold(1.5);
        // ---------------------------------------------------------------- the ground
        h.Mark("paint");
        h.Click(TipOf(h, w, "Rectangle"), "rectangle", 0.3);
        var chips = Chips(w);
        ChipRect(h, chips[3], 1, 1, 1, 1, "dirt");
        h.DragCells(map, Line((12, 21), (14, 13)).Concat(Line((14, 13), (14, 2))), "path", 0.5);
        h.Click(TipOf(h, w, "Ellipse"), "ellipse", 0.3);
        chips = Chips(w);
        ChipRect(h, chips[5], 2, 1, 2, 1, "water");
        h.DragCells(map, Line((3, 3), (9, 8)), "pond", 0.6);
        h.Click(TipOf(h, w, "Pencil"), "pencil", 0.3);
        chips = Chips(w);
        int tree = Enumerable.Range(0, w.ObjectCount).Where(i => w.ObjectTitle(i).Contains("ree") && w.ObjectRect(i).Width >= 4)
            .OrderBy(i => Math.Abs(w.ObjectRect(i).Width - 5) + Math.Abs(w.ObjectRect(i).Height - 5)).First();
        var tr = w.ObjectRect(tree);
        ChipRect(h, chips[0], tr.X, tr.Y, tr.Right - 1, tr.Bottom - 1, "tree");
        foreach (var (x, y, n) in new[] { (18, 1, 1), (24, 8, 2), (2, 13, 3), (19, 16, 4), (24, 17, 5) })
            h.ClickCell(map, x, y, "tree " + n, 0.3);
        h.Hold(0.6);
        // ---------------------------------------------------------------- the upper layer: a tree Link walks under
        h.Mark("upper");
        h.KeyTap(w, Avalonia.Input.Key.F6, PhysicalKey.F6, "F6", "f6"); h.Hold(0.8);
        chips = Chips(w);
        ChipRect(h, chips[0], tr.X, tr.Y, tr.Right - 1, tr.Bottom - 1, "tree top");
        h.ClickCell(map, 7, 10, "over the path", 1.6);
        // ---------------------------------------------------------------- an event: the old man and his lamp
        h.Mark("event");
        h.KeyTap(w, Avalonia.Input.Key.F7, PhysicalKey.F7, "F7", "f7");
        h.Hold(0.6);
        h.DoubleCell(map, 17, 10, "new event", () => w.OwnedWindows.Any(o => o is EventWindow && o.IsVisible));
        var ev = h.Dialog<EventWindow>();
        h.Shot(0.8);
        h.Click(h.Find<TextBox>(ev, t => t.Text == "Event 1"), "name", 0.2);
        h.SelectAll(); h.Type("Old man"); h.Hold(0.3);
        h.Pick(h.Find<ComboBox>(ev, c => (c.SelectedItem as string ?? "").StartsWith("(none")), "Elder", "graphic");
        h.Mark("text");
        AddCommand(h, ev, "text", "Show text", pick =>
        {
            var box = h.Find<TextBox>(pick, t => t.AcceptsReturn);
            h.Click(box, "text box", 0.2); h.SelectAll();
            h.Type("Ah, a visitor! It's dangerous"); h.Enter(); h.Type("out there. Take this lamp."); h.Hold(0.8);
        }, Log);
        h.Mark("give");
        AddCommand(h, ev, "give", "Give an item", pick =>
        {
            var box = pick.GetVisualDescendants().OfType<ComboBox>().Where(c => c.IsEffectivelyVisible).FirstOrDefault();
            if (box != null) h.Pick(box, "Lamp", "item");
        }, Log, browse: true);
        h.Hold(1.2);
        h.Click(h.Find<Button>(ev, b => Txt(b) == "OK"), "event ok", 1.0);
        // ---------------------------------------------------------------- a chest in two clicks
        h.Mark("chest");
        h.ClickCell(map, 22, 12, "menu", 0.6, MouseButton.Right);
        h.Click(h.Find<MenuItem>(w.FilmMenu, m => (m.Header as string) == "Quick event"), "quick", 0.6);
        var chest = h.Find<MenuItem>(w.FilmMenu, m => (m.Header as string ?? "").Contains("hest"), false)
            ?? Hand_FindInPopups(h, w, m => (m.Header as string ?? "").Contains("hest"));
        h.Click(chest, "chest", 0.8);
        if (w.OwnedWindows.FirstOrDefault(o => o is EventWindow && o.IsVisible) is EventWindow cw)
        {
            h.Shot(1.2);
            h.Click(h.Find<Button>(cw, b => Txt(b) == "OK"), "chest ok", 0.8);
        }
        // ---------------------------------------------------------------- Link's start, then Test play
        h.Mark("start");
        h.ClickCell(map, 13, 18, "start menu", 0.8, MouseButton.Right);
        h.Click(h.Find<MenuItem>(w.FilmMenu, m => (m.Header as string) == "Set Link's start here"), "start here", 1.6);
        h.Mark("play");
        h.Combo(Avalonia.Input.Key.S, RawInputModifiers.Control, PhysicalKey.S, "s", "save");
        h.Move(TipOf(h, w, "Play the game with your changes")); h.Hold(0.6);
        MainWindow.GameFolderOverride = Path.GetFullPath(Path.Combine(folder, "..", "..", "..", "..", "..", "tf_film"));
        w.TestStart = psi =>
        {
            File.WriteAllLines(Path.Combine(folder, "testplay_args.txt"), new[] { psi.FileName, psi.WorkingDirectory }.Concat(psi.ArgumentList));
            Log("test play: " + string.Join(" ", psi.ArgumentList));
        };
        h.KeyTap(w, Avalonia.Input.Key.F9, PhysicalKey.F9, "F9", "f9");
        h.Hold(1.5);
        // ---------------------------------------------------------------- the database, tab after tab
        h.Mark("db");
        h.KeyTap(w, Avalonia.Input.Key.F8, PhysicalKey.F8, "F8", "f8");
        var db = h.Dialog<DatabaseWindow>();
        db.Width = w.ClientSize.Width; db.Height = w.ClientSize.Height;
        h.Settle(400); h.Shot(1.4);
        foreach (var tip in new[] { "The dungeons' guardians", "Link's items", "What the shops sell", "The game's music tracks",
                                    "The pictures of the HUD", "Every message of the game", "Link's pictures", "The game's enemies" })
        { h.Mark("db " + tip); h.Click(TipOf(h, db, tip), "db " + tip, 1.5); }
        h.Click(h.Find<Button>(db, b => Txt(b) == "Cancel"), "db closed", 0.8);
        h.Mark("end");
    }

    private static Point Cell2(Controls.PixelGrid g, int x, int y) => g.PointOf(new PixelPoint(x, y));

    private static MenuItem Hand_FindInPopups(Hand h, MainWindow w, Func<MenuItem, bool> ok)
    {
        for (int i = 0; i < 100; i++)
        {
            foreach (var m in w.GetVisualDescendants().OfType<MenuItem>().Where(m => m.IsSubMenuOpen))
                foreach (var pop in m.GetVisualDescendants().OfType<Popup>())
                    if (pop.Child?.GetVisualDescendants().OfType<MenuItem>().FirstOrDefault(x => x.IsEffectivelyVisible && ok(x)) is { } hit) return hit;
            if (w.FilmMenu is { IsOpen: true } cm)
                foreach (var m in cm.GetVisualDescendants().OfType<MenuItem>().Where(m => m.IsSubMenuOpen))
                    foreach (var pop in m.GetVisualDescendants().OfType<Popup>())
                        if (pop.Child?.GetVisualDescendants().OfType<MenuItem>().FirstOrDefault(x => x.IsEffectivelyVisible && ok(x)) is { } hit2) return hit2;
            h.Settle(20);
        }
        throw new Exception("no menu item");
    }

    private static void FilmGdReal(MainWindow w, Hand h, Action<string> Log)
    {
        h.Mark("b15");
        h.Shot(2.5);
        // the maps of the whole game, scrolled
        var lw = TipOf(h, w, "Light World");
        if (lw.FindAncestorOfType<ScrollViewer>() is { } tree)
        {
            h.MoveAt(lw, new Point(120, 14), 0.8);
            double end = Math.Max(0, tree.Extent.Height - tree.Viewport.Height);
            h.ScrollSmooth(tree, end * 0.25); h.Hold(1.2);
            h.ScrollSmooth(tree, end * 0.5); h.Hold(1.2);
            h.ScrollSmooth(tree, 0); h.Hold(0.4);
        }
        h.Click(TipOf(h, w, "Light World > Kakariko"), "kakariko", 2.0);
        h.Click(TipOf(h, w, "Zoom 1×"), "zoom 1", 3.0);
        h.MoveAt(w.MapGrid, new Point(w.MapGrid.Bounds.Width * 0.6, w.MapGrid.Bounds.Height * 0.4), 2.0);
        // a scene of the story, an event of the project
        var scenes = w.BookModel.Events.Where(e => e.Pages.Any(p => p.Trigger == EventTrigger.Scene)).ToList();
        foreach (var e in scenes) Log($"scene: {e.Name} {e.Map} {e.X},{e.Y}");
        var sc = scenes.Where(e => e.Map.StartsWith("area:")).OrderByDescending(e => e.Pages.Sum(p => p.Commands.Count)).FirstOrDefault() ?? scenes.First();
        bool room = sc.Map.StartsWith("room:");
        int id = int.Parse(sc.Map[(sc.Map.IndexOf(':') + 1)..], System.Globalization.NumberStyles.HexNumber);
        _ = w.GoToMap(room ? MapKind.Room : MapKind.Area, id);
        h.Settle(1500);
        h.Click(TipOf(h, w, "Zoom 2×"), "zoom 2", 0.6);
        h.KeyTap(w, Avalonia.Input.Key.F7, PhysicalKey.F7, "F7", "f7 real");
        h.Hold(1.0);
        Log($"scene chosen: {sc.Name} {sc.Map} {sc.X},{sc.Y}");
        var me = w.OpenEvents.FirstOrDefault(e => e.Source is ScriptRef r && r.Id == sc.Id);
        Log("scene event shown: " + (me != null));
        h.DoubleCell(w.MapGrid, me?.X ?? sc.X, me?.Y ?? sc.Y, "scene", () => w.OwnedWindows.Any(o => o is EventWindow && o.IsVisible), me != null ? () => _ = w.EditEvent(me) : null);
        var ev = h.Dialog<EventWindow>();
        h.Shot(2.5);
        var list = ev.GetVisualDescendants().OfType<ListBox>().Where(l => l.IsEffectivelyVisible).OrderByDescending(l => l.Bounds.Width).FirstOrDefault();
        if (list != null)
        {
            h.MoveAt(list, new Point(list.Bounds.Width * 0.3, 40), 2.0);
            h.MoveAt(list, new Point(list.Bounds.Width * 0.45, Math.Min(list.Bounds.Height - 20, 180)), 3.0);
        }
        h.Click(h.Find<Button>(ev, b => Txt(b) == "Cancel"), "scene closed", 2.0);
        h.Mark("end");
    }
}
