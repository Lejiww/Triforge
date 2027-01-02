using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Editor.Views.Docking;

namespace Triforge.Editor;

// --docks: the panels round the map. First the arrangement as plain data, then the window with the mouse.
internal static partial class SelfTest
{
    private static void DocksTest(MainWindow w, string folder, Action<string> log)
    {
        int checks = 0;
        void Check(bool good, string label)
        {
            log($"{(good ? "PASS" : "FAIL")} docks: {label}");
            if (!good) throw new InvalidOperationException(label);
            checks++;
        }
        DockRules(Check);
        DockFiles(Check, folder);
        DockWindow(w, folder, log, Check);
        log($"DOCKS: {checks} checks passed");
    }

    private static readonly string[] kStamp = { DockPanels.Maps, DockPanels.Tiles, DockPanels.Inspector }, kPlace = { DockPanels.Maps, DockPanels.Events, DockPanels.Inspector }, kPaint = { DockPanels.Tools },
        kScratch = { DockPanels.Maps, DockPanels.Tiles, DockPanels.Scratch };

    // whatever the layout and the window: every panel with something to show is found, nothing lies over anything, the map has room
    private static string DockFault(DockLayout l, DockView v)
    {
        var plan = DockPlan.Of(l, v);
        var room = new Rect(v.Room);
        foreach (var p in DockPanels.All.Select(p => p.Id).Where(p => v.There(p) && !l.IsClosed(p)))
            if (plan.Frames.Count(f => f.Tabs.Contains(p)) + plan.Strips.Count(s => s.Tabs.Contains(p)) != 1) return p + " is not found once";
        if (plan.Frames.Any(f => !f.Tabs.Contains(f.Active))) return "a place with no tab in front";
        var parts = plan.Frames.Select(f => (f.Active, f.Place)).Concat(plan.Edges.Select(e => ("edge " + e.Side, e.Place))).Concat(plan.Splits.Select(s => ("split", s.Place)))
            .Concat(plan.Strips.Select(s => ("strip " + s.Active, s.Place))).Append(("map", plan.Map)).ToList();
        foreach (var (name, r) in parts)
            if (!double.IsFinite(r.Width + r.Height + r.X + r.Y) || r.Width < 1 || r.Height < 1 || !room.Inflate(0.01).Contains(r)) return $"{name} at {r} in {room.Size}";
        for (int i = 0; i < parts.Count; i++)
            for (int k = i + 1; k < parts.Count; k++)
                if (parts[i].Item2.Deflate(0.01).Intersects(parts[k].Item2.Deflate(0.01))) return $"{parts[i].Item1} over {parts[k].Item1}";
        foreach (var s in plan.Strips) if (s.Out.Width < 1 || s.Out.Height < 1 || !room.Inflate(0.01).Contains(s.Out)) return "slid out of the window: " + s.Active;
        double most = Math.Min(340, v.Room.Width * 0.4);
        return plan.Map.Width < most - 0.01 ? $"the map is only {plan.Map.Width:0} wide" : plan.Map.Height < Math.Min(180, v.Room.Height * 0.4) ? $"the map is only {plan.Map.Height:0} high" : null;
    }

    private static void DockRules(Action<bool, string> check)
    {
        static DockView View(double w, double h, string[] there, bool small = false, bool below = false) => new(new Size(w, h), small, there.Contains, below);
        static DockPlan.Frame At(DockPlan p, string id) => p.Frames.First(f => f.Active == id);

        // the usual layout is the editor as it was
        var usual = DockPanels.Usual();
        var plan = DockPlan.Of(usual, View(1400, 660, kStamp));
        check(At(plan, DockPanels.Maps).Place.Right + DockPlan.Edge == 312 && At(plan, DockPanels.Inspector).Place.Width == 343 && At(plan, DockPanels.Tiles).Place.Width == 1400
            && plan.Map.Bottom + DockPlan.Edge == At(plan, DockPanels.Tiles).Place.Y, "the usual layout: maps 312 wide at the left, the tiles under the whole width, the inspector at the right");
        plan = DockPlan.Of(usual, View(900, 420, kStamp, small: true));
        check(At(plan, DockPanels.Tiles).Side == DockSide.Left && At(plan, DockPanels.Tiles).Place.Bottom < At(plan, DockPanels.Maps).Place.Y, "in a small window the tiles are above the maps");
        check(DockPlan.Of(usual, View(1400, 660, kPaint, below: true)).Frames.Single().Side == DockSide.Bottom, "\"Bar below\" puts the tools under the map");

        // moving
        var l = DockPanels.Usual();
        check(l.Move(DockPanels.Maps, new DockSpot(DockSide.Right, DockPanels.Inspector, DockWhere.Before)) && l.Right[0].Panels[0] == DockPanels.Maps && l.Right.Count == 2, "a panel above another one");
        check(l.Move(DockPanels.Events, new DockSpot(DockSide.Right, DockPanels.Maps, DockWhere.Tab)) && l.Right[0].Panels.SequenceEqual(new[] { DockPanels.Maps, DockPanels.Events }) && l.Right[0].Active == DockPanels.Events, "a panel as a tab beside another one");
        check(l.Step(DockPanels.Events, 1) && l.Right.Count == 3 && l.Right[1].Panels[0] == DockPanels.Events, "a step down takes it out of the tabs");
        check(l.Step(DockPanels.Events, 1) && l.Right[2].Panels[0] == DockPanels.Events && !l.Step(DockPanels.Events, 1), "a step down goes past the next place, and no further than the end");
        check(!l.Move(DockPanels.Events, new DockSpot(DockSide.Right)) && !l.Move(DockPanels.Maps, new DockSpot(DockSide.Left, DockPanels.Maps)), "where it is already, and beside itself: nothing");
        l.Close(DockPanels.Maps);
        check(l.IsClosed(DockPanels.Maps) && l.SideOf(DockPanels.Maps) == DockSide.Right && l.Open(DockPanels.Maps) && !l.IsClosed(DockPanels.Maps), "a closed panel keeps its place");
        l.SetSize(DockSide.Left, 400); l.SwapSides();
        check(l.RightSize == 400 && l.SideOf(DockPanels.Maps) == DockSide.Left, "left and right swapped, their widths too");

        // places to let go on
        plan = DockPlan.Of(usual, View(1400, 660, kStamp));
        var drops = plan.Drops(DockPanels.Maps, new Size(1400, 660));
        string On(double x, double y) => drops.FirstOrDefault(d => d.Hit.Contains(new Point(x, y)))?.Text;
        check(On(1200, 60) == "Above Inspector" && On(1200, 340) == "Below Inspector" && On(1200, 180) == "A tab beside Inspector" && On(1200, 8) == "A tab beside Inspector", "over a panel: above, below, as a tab (its title bar too)");
        check(On(60, 560) == "Left of Tiles" && On(1380, 560) == "Right of Tiles" && On(700, 560) == "A tab beside Tiles", "over a panel under the map: left, right, as a tab");
        check(On(1000, 180) == "At the right" && On(680, 330) == "Under the map" && On(700, 100) == null && On(100, 100) == null, "over the map: the side meant; its middle and the panel's own place: nothing");
        foreach (var d in drops)
        {
            var next = usual.Copy();
            check(next.Move(DockPanels.Maps, d.Spot) && DockFault(next, View(1400, 660, kStamp)) == null, $"let go at \"{d.Text}\": another layout, and a whole one");
        }

        // anything a hand can do, in windows of any size
        var chance = new Random(20270101);
        string fault = null;
        int tried = 0;
        var ids = DockPanels.All.Select(p => p.Id).ToArray();
        for (int round = 0; round < 60 && fault == null; round++)
        {
            l = DockPanels.Ready[round % DockPanels.Ready.Count].Make();
            for (int i = 0; i < 40 && fault == null; i++)
            {
                string p = ids[chance.Next(ids.Length)], other = ids[chance.Next(ids.Length)];
                switch (chance.Next(8))
                {
                    case 0: case 1: case 2: l.Move(p, new DockSpot(DockLayout.Sides[chance.Next(3)])); break;
                    case 3: case 4: l.Move(p, new DockSpot(l.SideOf(other), other, (DockWhere)chance.Next(3)), chance.Next(2) == 0); break;
                    case 5: l.Step(p, chance.Next(2) * 2 - 1); break;
                    case 6: l.GroupOf(p).Pinned = chance.Next(3) > 0; if (chance.Next(4) == 0) l.Close(p); else l.Open(p); break;
                    default: l.SetSize(DockLayout.Sides[chance.Next(3)], chance.Next(1700)); l.GroupOf(p).Share = chance.NextDouble() * 6 + 0.05; break;
                }
                if (ids.Any(x => DockLayout.Sides.SelectMany(l.Groups).Count(g => g.Panels.Contains(x)) != 1)) fault = "a panel lost or twice";
                if (l.Copy().Repair().Text() != l.Text()) fault = "a whole layout changed by its own repair";
                foreach (var size in new[] { new Size(1400, 660), new Size(1272, 520), new Size(640, 360), new Size(900, 420), new Size(2540, 1240) })
                    foreach (var there in new[] { kStamp, kPlace, kPaint, kScratch, ids })
                    {
                        bool small = size.Width < 1200;
                        fault ??= DockFault(l, View(size.Width, size.Height, there, small, there == kPaint && i % 2 == 0)) is { } f ? $"{f} ({size}, {l.Text()})" : null;
                        tried++;
                    }
            }
        }
        check(fault == null, $"{tried} arrangements made at random: every panel found once, nothing over anything, the map keeps its room. {fault}");
    }

    private static void DockFiles(Action<bool, string> check, string folder)
    {
        string file = Path.Combine(folder, "layout-files", "gd-layouts.json");
        var s = DockStore.Load(file, null, out string said);
        check(said == null && s.Current.Name == "Default" && s.Layouts.Count == DockPanels.Ready.Count && !s.Current.Changed, "no file: the ready layouts, Default in use");

        // the older settings
        DockLayout Old(params string[] lines) => MainWindow.OldDocks(lines);
        check(Old("A", "@dock L 312 0", "@stamp Auto", "@mapmenu True", "@autohide False", "Lake").Text() == DockPanels.Usual().Text(), "older settings never touched: the usual layout");
        var o = Old("B", "@dock R 420 380", "@stamp Side", "@mapmenu True", "@autohide False");
        check(o.BrushBar && o.RightSize == 420 && o.LeftSize == 380 && o.SideOf(DockPanels.Maps) == DockSide.Right && o.SideOf(DockPanels.Tiles) == DockSide.Right && o.SideOf(DockPanels.Inspector) == DockSide.Left,
            "older settings: dock right, both widths, side assets and \"Bar below\" taken over");
        o = Old("A", "@dock L 312 0", "@stamp Bottom", "@autohide True");
        check(!o.GroupOf(DockPanels.Tiles).BesideWhenSmall && !o.GroupOf(DockPanels.Tiles).Pinned && !o.GroupOf(DockPanels.Maps).Pinned && o.GroupOf(DockPanels.Inspector).Pinned, "older settings: bottom assets and auto-hide taken over");
        check(Old().Text() == DockPanels.Usual().Text() && Old("", "@dock", "@stamp what", "@autohide x").Text() == DockPanels.Usual().Text(), "an empty or odd older file: the usual layout");
        check(DockStore.Load(file, () => Old("A", "@dock R 312 0"), out _).Current.Now.SideOf(DockPanels.Maps) == DockSide.Right, "with no layouts file yet the older settings are in Default");

        // names
        var mine = DockPanels.Usual();
        mine.Move(DockPanels.Maps, new DockSpot(DockSide.Right));
        check(s.SaveAs("  ", mine) != null && s.SaveAs("painting", mine) != null && s.SaveAs("  My maps  ", mine) == null && s.Current.Name == "My maps", "a layout saved under a name: not an empty one, not one of the editor's own");
        check(s.SaveAs("my MAPS", DockPanels.Usual()) == null && s.Own.Count() == 1, "the same name again writes over it");
        check(s.SaveAs(new string('x', 90), mine) == null && s.Current.Name.Length == DockStore.LongestName, "a name too long is cut");
        check(s.Rename("my maps", s.Current.Name) != null && s.Rename("Default", "Mine") != null && s.Rename("my maps", "Left _ handed \u00e9") == null, "renamed: not to a name in use, not the editor's own");
        s.Save(file);
        var again = DockStore.Load(file, null, out said);
        check(said == null && again.Write() == s.Write() && again.Own.Count() == 2 && again.Current.Name == s.Current.Name, "written and read again: the same layouts, the same one in use");
        check(again.Delete("Default") != null && again.Delete(again.Current.Name) == null && again.Current.Name == "Default", "deleted: not the editor's own; then Default is in use");

        // files that are not right
        DockStore Read(string text) { File.WriteAllText(file, text); return DockStore.Load(file, null, out said); }
        foreach (string bad in new[] { "", "{", "null", "[1,2]", "hello", "{\"Layouts\":5}" })
        {
            File.Delete(file + ".unreadable");
            s = Read(bad);
            check(said != null && s.Current.Name == "Default" && !File.Exists(file) && File.ReadAllText(file + ".unreadable") == bad, $"a file that cannot be read (\"{bad}\"): the usual layout, the file kept aside");
        }
        s = Read("""{"Version":9,"Last":"Odd","New":true,"Layouts":[null,{"Name":"Odd","Now":{"Left":[{"Panels":["maps","maps","radar"],"Active":"radar","Share":-4},null,{"Panels":null},{"Panels":["radar"]}],"Right":null,"LeftSize":99999,"RightSize":-3,"BottomSize":5,"Closed":["radar","maps",null]}},{"Name":"Odd","Kept":{}},{"Ready":"holograms","Name":"Holograms","Now":{}},{"Ready":"painting","Now":{"RightSize":500}},{"Name":"Empty"}]}""");
        var odd = s.Current.Now;
        check(said == null && s.Current.Name == "Odd" && odd.Left.Count == 3 && odd.LeftSize == DockLayout.MostSize && odd.RightSize == 0 && odd.BottomSize == DockLayout.LeastSize && odd.Closed.SequenceEqual(new[] { DockPanels.Maps })
            && DockPanels.All.All(p => DockLayout.Sides.SelectMany(odd.Groups).Count(g => g.Panels.Contains(p.Id)) == 1), "panels unknown or named twice left out, missing ones put at their usual place, odd sizes made usable");
        check(s.Find("Odd 2") != null && s.Find("Holograms") is { Ready: null } && s.Find("Painting").Now.RightSize == 500 && s.Find("Empty") == null, "two of one name are told apart; a ready layout of a later version is kept as an own one");
    }

    private static void DockWindow(MainWindow w, string folder, Action<string> log, Action<bool, string> check)
    {
        void Settle(int ms = 90) { Pump(Task.Delay(ms)); w.UpdateLayout(); Pump(Task.Delay(30)); }
        void Size(int width, int height) { w.Width = width; w.Height = height; Settle(150); Settle(); }
        void Shot(string name) => Snap(w, Path.Combine(folder, name + ".png"));
        T Named<T>(string n) where T : Control => w.GetVisualDescendants().OfType<T>().First(x => x.Name == n && x.IsEffectivelyVisible);
        Point In(Control c, double x = 0.5, double y = 0.5) => c.TranslatePoint(new Point(c.Bounds.Width * x, c.Bounds.Height * y), w).Value;
        var docks = w.Docks;
        Point Grip(string id) => docks.Frame(id).Bar.TranslatePoint(new Point(14, docks.Frame(id).Bar.Bounds.Height / 2), w).Value;
        Point Drop(string panel, string text) => docks.DropPlaces.First(d => d.Text == text).Hit.Center is var p ? docks.TranslatePoint(p, w).Value : default;
        void Press(Point p) => w.MouseDown(p, MouseButton.Left);
        void Move(Point p) => w.MouseMove(p, RawInputModifiers.LeftMouseButton);
        void Drag(string panel, string text, string shot = null)
        {
            var from = Grip(panel);
            w.MouseMove(from); Press(from); Move(from + new Point(3, 2)); Move(from + new Point(12, 9));
            check(docks.Dragged == panel && docks.DropPlaces.Count >= 2, $"{panel} is taken by its title bar");
            var to = Drop(panel, text);
            Move(to); Settle(40);
            check(docks.DropNow?.Text == text, $"over its place: {docks.DropNow?.Text}");
            if (shot != null) Shot(shot);
            w.MouseUp(to, MouseButton.Left); Settle();
            check(docks.Dragged == null, $"{panel} let go: {text}");
        }
        void Click(Control c) { var p = In(c); w.MouseMove(p); w.MouseDown(p, MouseButton.Left); w.MouseUp(p, MouseButton.Left); Settle(); }
        double MapWide() => docks.Plan.Map.Width;

        string file = MainWindow.TestLayoutsFile = Path.Combine(folder, "layouts", "gd-layouts.json");
        w.LoadLayouts(null);
        Pump(w.Open(Find(w.Maps, MapKind.Area, 0x2c)));
        w.SetLayer(EditLayer.Lower); w.SetTool(PaintTool.Pencil); Settle();
        w.OpenInspector(SideTab.Map); Settle(200);
        Shot("default-stamp");
        check(docks.SideOf(DockPanels.Tiles) == DockSide.Bottom && docks.Seen(DockPanels.Maps) && docks.Seen(DockPanels.Inspector), "the usual layout in the window");

        // ---- dragged with the mouse
        Drag(DockPanels.Maps, "Below Inspector", "drag-below-inspector");
        check(docks.SideOf(DockPanels.Maps) == DockSide.Right && docks.Frame(DockPanels.Maps).Bounds.Y > docks.Frame(DockPanels.Inspector).Bounds.Y && File.Exists(file), "the maps are under the inspector, and kept in the file");
        Shot("maps-below-inspector");
        Drag(DockPanels.Tiles, "At the left", "drag-tiles-left");
        check(docks.SideOf(DockPanels.Tiles) == DockSide.Left && docks.Frame(DockPanels.Tiles).Bounds.Height > docks.Bounds.Height - 2, "the tiles down the whole left side");
        check(Named<ComboBox>("StampLayout").SelectedIndex == 1, "the tiles' own switch says \"at the side\"");
        Shot("tiles-left");
        Drag(DockPanels.Maps, "A tab beside Tiles", "drag-tab");
        check(docks.Seen(DockPanels.Maps) && !docks.Seen(DockPanels.Tiles) && docks.Layout.Together(DockPanels.Maps, DockPanels.Tiles), "the maps and the tiles share a place");
        Click(Named<Button>("DockTab_tiles"));
        check(docks.Seen(DockPanels.Tiles) && !docks.Seen(DockPanels.Maps), "a click on a tab brings it to the front");
        Shot("tabs");
        var tab = In(Named<Button>("DockTab_maps"));
        Press(tab); Move(tab + new Point(9, 9)); Move(Drop(DockPanels.Maps, "Under the map")); Settle(40); Shot("drag-out-of-tabs"); w.MouseUp(Drop(DockPanels.Maps, "Under the map"), MouseButton.Left); Settle();
        check(docks.SideOf(DockPanels.Maps) == DockSide.Bottom && docks.Seen(DockPanels.Maps) && docks.Seen(DockPanels.Tiles), "a tab dragged out has a place of its own");
        string before = docks.Layout.Text();
        var grip = Grip(DockPanels.Maps);
        Press(grip); Move(grip + new Point(0, -60)); w.KeyPress(Avalonia.Input.Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null); Settle(40);
        check(docks.Dragged == null && docks.Layout.Text() == before, "Esc: it stays where it is");
        w.MouseUp(grip, MouseButton.Left); Settle(40);
        Press(grip); Move(grip + new Point(0, -40)); var middle = docks.TranslatePoint(docks.Plan.Map.Position + new Point(docks.Plan.Map.Width / 2, docks.Plan.Map.Height * 0.3), w).Value; Move(middle); w.MouseUp(middle, MouseButton.Left); Settle(40);
        check(docks.Layout.Text() == before, "let go over the middle of the map: it stays where it is");

        // ---- the edges and the lines between
        w.RestoreLayout(); Settle(150);
        check(docks.Layout.Text() == DockPanels.Usual().Text() && !w.LayoutInUse.Changed, "back to how it was");
        void Pull(Control line, Point by) { var p = In(line); w.MouseMove(p); Press(p); Move(p + by / 2); Move(p + by); w.MouseUp(p + by, MouseButton.Left); Settle(60); }
        void Twice(Control line) { var p = In(line); w.MouseMove(p); for (int i = 0; i < 2; i++) { Press(p); w.MouseUp(p, MouseButton.Left); } Settle(60); }
        double wide = docks.Frame(DockPanels.Maps).Bounds.Width, high = docks.Frame(DockPanels.Tiles).Bounds.Height, insp = docks.Frame(DockPanels.Inspector).Bounds.Width;
        Pull(Named<Border>("DockEdgeLeft"), new Point(70, 0)); Pull(Named<Border>("DockEdgeRight"), new Point(-40, 0)); Pull(Named<Border>("DockEdgeBottom"), new Point(0, 60));
        check(Math.Abs(docks.Frame(DockPanels.Maps).Bounds.Width - wide - 70) < 1 && Math.Abs(docks.Frame(DockPanels.Inspector).Bounds.Width - insp - 40) < 1 && Math.Abs(docks.Frame(DockPanels.Tiles).Bounds.Height - high + 60) < 1, "the three edges follow the mouse");
        Pull(Named<Border>("DockEdgeLeft"), new Point(1200, 0));
        check(MapWide() >= 339, $"an edge pulled too far leaves the map its room ({MapWide():0})");
        Twice(Named<Border>("DockEdgeLeft")); Twice(Named<Border>("DockEdgeRight")); Twice(Named<Border>("DockEdgeBottom"));
        check(docks.Frame(DockPanels.Maps).Bounds.Width == wide && docks.Frame(DockPanels.Inspector).Bounds.Width == insp && docks.Frame(DockPanels.Tiles).Bounds.Height == high, "a double click on an edge: the usual size");
        docks.MoveTo(DockPanels.Maps, new DockSpot(DockSide.Right)); Settle();
        double half = docks.Frame(DockPanels.Inspector).Bounds.Height;
        Pull(Named<Border>("DockSplit0"), new Point(0, -50));
        check(Math.Abs(docks.Frame(DockPanels.Inspector).Bounds.Height - half + 50) < 1, "the line between two panels follows the mouse");
        Twice(Named<Border>("DockSplit0"));
        check(Math.Abs(docks.Frame(DockPanels.Inspector).Bounds.Height - half) < 1, "a double click on it: the usual parts");

        // ---- slid away
        w.RestoreLayout(); Settle(150);
        double seen = MapWide();
        Click(Named<Button>("DockPin_maps"));
        check(!docks.Seen(DockPanels.Maps) && MapWide() > seen + 250, "unpinned: only its name at the edge, the map has the room");
        Shot("slid-away");
        var rail = Named<Border>("SideAssetReveal");
        w.MouseMove(In(rail)); Settle(200);
        check(docks.Seen(DockPanels.Maps) && docks.SlidOut == DockPanels.Maps && MapWide() > seen + 250, "pointed at: it slides out over the map");
        Shot("slid-out");
        w.MouseMove(In(docks, 0.7, 0.3)); Settle(600);
        check(!docks.Seen(DockPanels.Maps), "the mouse gone: back to the edge");
        Click(Named<Button>("DockStrip_maps")); w.MouseMove(In(docks, 0.7, 0.3)); Settle(600);
        check(docks.Seen(DockPanels.Maps), "clicked: it stays out without the mouse");
        var tiles = (int[,])w.OpenTiles.Clone();
        w.MouseMove(In(rail)); Click(Named<Button>("DockPin_maps"));
        check(docks.Seen(DockPanels.Maps) && docks.SlidOut == null && Math.Abs(MapWide() - seen) < 1, "its pin: it stays again");
        check(tiles.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()), "no tile was drawn by any of it");

        // ---- closed and found again
        Click(Named<Button>("DockClose_maps")); Click(Named<Button>("DockClose_tiles")); Click(Named<Button>("DockClose_inspector"));
        check(!docks.Seen(DockPanels.Maps) && !docks.Seen(DockPanels.Tiles) && !docks.Seen(DockPanels.Inspector) && MapWide() > w.Width - 4, "all closed: the map alone");
        var picker = Named<Button>("WorkspacePanelPicker");
        List<MenuItem> Menu() { picker.Flyout.ShowAt(picker); Settle(); return ((MenuFlyout)picker.Flyout).Items.OfType<MenuItem>().ToList(); }
        void Choose(MenuItem i) { i.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); picker.Flyout.Hide(); Settle(); }
        MenuItem Entry(string text, string sub = null) { var i = Menu().First(m => m.Header as string is { } h && (h == text || h.StartsWith(text + "  ("))); return sub == null ? i : i.Items.OfType<MenuItem>().First(m => m.Header as string == sub); }
        check(DockPanels.All.All(p => Menu().Any(m => (m.Header as string)?.StartsWith(p.Name) == true)), "the Layout menu lists every panel");
        ShotOfMenu("menu");
        foreach (string p in new[] { "Maps", "Tiles", "Inspector" }) Choose(Entry(p, "Show"));
        check(docks.Seen(DockPanels.Maps) && docks.Seen(DockPanels.Tiles) && docks.Seen(DockPanels.Inspector), "opened again from the Layout menu");
        Choose(Entry("Maps", "Move to the right"));
        check(docks.SideOf(DockPanels.Maps) == DockSide.Right, "moved by the menu");
        Choose(Entry("Maps", "One place up"));
        check(docks.Frame(DockPanels.Maps).Bounds.Y < docks.Frame(DockPanels.Inspector).Bounds.Y, "one place up by the menu");
        void ShotOfMenu(string name)
        {
            foreach (var i in Menu().Where(m => m.Header as string == "Maps  (closed)" || m.Header as string == "Maps")) i.IsSubMenuOpen = true;
            Settle();
            Shot(name);
            if (picker.Flyout is MenuFlyout && TopLevel.GetTopLevel(Menu()[0]) is PopupRoot root)
            {
                for (int i = 0; i < 5; i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
                if (root.CaptureRenderedFrame() is { } f) SavePng(f, Path.Combine(folder, name + "-popup.png"));
            }
            picker.Flyout.Hide(); Settle();
        }

        // ---- kept under a name
        check(w.SaveLayoutAs("Maps right") == null && w.LayoutInUse.Name == "Maps right" && !w.LayoutInUse.Changed, "saved under a name");
        w.UseLayout("Default"); Settle();
        check(w.LayoutInUse.Changed, "Default keeps what was changed in it");
        w.RestoreLayout(); Settle();
        w.UseLayout("Maps right"); Settle();
        check(docks.SideOf(DockPanels.Maps) == DockSide.Right, "chosen again: the maps are at the right");
        docks.MoveTo(DockPanels.Maps, new DockSpot(DockSide.Left)); Settle();
        var other = DockStore.Load(file, null, out _);   // (a second editor, open at the same time)
        other.SaveAs("From elsewhere", DockPanels.Usual()); other.Save(file);
        w.RestoreLayout(); Settle();
        check(docks.SideOf(DockPanels.Maps) == DockSide.Right && DockStore.Load(file, null, out _) is { } both && both.Find("From elsewhere") != null && both.Last == "Maps right", "back to how it was saved; a layout saved by a second editor is still there");
        check(w.RenameLayout("Maps at the right") == null && w.Layouts.Find("Maps right") == null, "renamed");
        w.LoadLayouts(null); Settle();
        check(w.LayoutInUse.Name == "Maps at the right" && docks.SideOf(DockPanels.Maps) == DockSide.Right, "started again: the last layout");
        check(w.DeleteLayout() == null && w.LayoutInUse.Name == "Default" && docks.SideOf(DockPanels.Maps) == DockSide.Left, "deleted: Default");
        File.WriteAllText(file, "{ broken");
        w.LoadLayouts(null); Settle();
        check(w.LayoutInUse.Name == "Default" && docks.Seen(DockPanels.Maps) && docks.Seen(DockPanels.Tiles) && File.Exists(file + ".unreadable"), "a broken file: the usual layout, a whole window");

        // ---- a window of its own, and the map alone
        foreach (string id in new[] { DockPanels.Maps, DockPanels.Tiles })
        {
            w.OwnWindow(id); Settle(200);
            var own = w.OwnedWindows.Single(o => o.Title == DockPanels.NameOf(id));
            check(!docks.Seen(id) && docks.Frame(id).Body == null, $"{id}: in a window of its own");
            Snap(own, Path.Combine(folder, $"own-window-{id}.png"));
            own.Close(); Settle(200);
            check(docks.Seen(id) && docks.Frame(id).Body != null, $"{id}: its window closed, it is back in its place");
        }
        w.TestKey(Avalonia.Input.Key.Tab); Settle();
        check(DockPanels.All.All(p => !docks.Seen(p.Id)) && MapWide() > w.Width - 4, "Tab: the map alone");
        w.TestKey(Avalonia.Input.Key.Tab); Settle();
        check(docks.Seen(DockPanels.Maps) && docks.Seen(DockPanels.Tiles) && docks.Seen(DockPanels.Inspector), "Tab again: all panels back");

        // ---- each ready layout, in each kind of work
        MainWindow.GameFolderOverride = Path.Combine(folder, "settings");
        void Modes(string name, bool all)
        {
            void See(string mode, string lead)
            {
                w.MouseMove(In(docks, 0.5, 0.4)); Settle(450);
                string fault = DockFault(docks.Layout, docks.View with { Room = docks.Bounds.Size });
                check(fault == null && (docks.Seen(lead) || docks.Plan.Strips.Any(s => s.Tabs.Contains(lead))), $"{name}, {mode}: {lead} is there, the map {docks.Plan.Map.Width:0} x {docks.Plan.Map.Height:0}. {fault}");
                Shot($"{name}-{mode}");
            }
            w.SetLayer(EditLayer.Lower); See("stamp", DockPanels.Tiles);
            if (!all) return;
            w.SetLayer(EditLayer.Events); See("events", DockPanels.Events);
            w.SetLayer(EditLayer.Lower);
        }
        foreach (var (id, name, _, _) in DockPanels.Ready)
        {
            w.UseLayout(name);
            Modes("ready-" + id, true);
        }
        // the inspector slid away: F4 brings it out and puts it back
        w.UseLayout("Painting"); w.MouseMove(In(docks, 0.3, 0.5)); Settle();
        w.TestKey(Avalonia.Input.Key.F4); Settle(500);
        check(docks.SlidOut == DockPanels.Inspector && docks.Seen(DockPanels.Inspector), "F4 slides the inspector out, and it waits for the mouse");
        Shot("painting-inspector-out");
        w.TestKey(Avalonia.Input.Key.F4); Settle();
        check(docks.SlidOut == null && w.InspectorShown, "F4 again: back to the edge");

        // Paint, Build and Generate: their tools are a panel like the others
        void Mode(ToggleButton mode, string shot, DockSide side)
        {
            mode.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump(w.WorkspaceSwitch); Settle(150);
            string fault = DockFault(docks.Layout, docks.View with { Room = docks.Bounds.Size });
            check(fault == null && docks.Seen(DockPanels.Tools) && docks.SideOf(DockPanels.Tools) == side && docks.Frame(DockPanels.Tools).Body.Bounds.Height > 150, $"{shot}: the tools are there. {fault}");
            Shot(shot);
            check(docks.Frame(DockPanels.Tools).Bar.GetVisualDescendants().OfType<TextBlock>().First(t => t.IsEffectivelyVisible) is var title && title.Bounds.Width >= title.DesiredSize.Width, $"{shot}: its title \"{title.Text}\" has its width");
        }
        foreach (string name in new[] { "Default", "Painting" })
        {
            w.UseLayout(name); Settle();
            Mode(w.PaintMode, "mode-paint-" + name.ToLowerInvariant(), name == "Default" ? DockSide.Left : DockSide.Right);
            if (name == "Default")
            {
                var draft = w.Shapes;
                Drag(DockPanels.Tools, "At the right");
                check(w.Shapes == draft && docks.SideOf(DockPanels.Tools) == DockSide.Right, "the brushes moved while painting: the same draft");
                docks.MoveTo(DockPanels.Tools, new DockSpot(DockSide.Bottom)); Settle();
                check(w.Shapes == draft && docks.Seen(DockPanels.Tools), "the brushes under the map: the same draft");
                Shot("mode-paint-under-the-map");
                w.RestoreLayout(); Settle();
                w.CanvasLayout.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
                check(docks.Layout.BrushBar && docks.Seen(DockPanels.Tools), "\"Bar below\": the brushes' bar under the map");
                Shot("mode-paint-bar-below");
                w.LibraryLayout.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            }
            Mode(w.GenerateMode, "mode-generate-" + name.ToLowerInvariant(), name == "Default" ? DockSide.Left : DockSide.Right);
            w.StampMode.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump(w.WorkspaceSwitch); Settle();
        }
        w.UseLayout("Default");
        Pump(w.Open(Find(w.Maps, MapKind.Room, 0x104))); Settle(200);
        Shot("room");
        check(docks.Seen(DockPanels.Tiles) && docks.Seen(DockPanels.Maps), "a room: its pieces are in the tiles' panel");
        Pump(w.Open(Find(w.Maps, MapKind.Area, 0x2c))); Settle(150);

        Size(1280, 720);
        foreach (var (id, name, _, _) in DockPanels.Ready) { w.UseLayout(name); Modes("1280-" + id, true); }
        foreach (int percent in new[] { 125, 150, 200 })
        {
            Size(1280 * percent / 100 > 1900 ? 1920 : 1600, percent == 200 ? 1080 : 900);
            w.SetInterfaceSize(percent); Settle(200);
            foreach (string name in new[] { "Default", "Painting" }) { w.UseLayout(name); Modes($"scale{percent}-{name.ToLowerInvariant()}", false); }
        }
        w.SetInterfaceSize(100);
        Size(1400, 860);
        w.UseLayout("Default"); Settle();
    }
}
