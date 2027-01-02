using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

/// <summary>
/// <c>--projects</c> (GD Editor 2, phase 2), on a copy of the game data made an empty project as the launcher's New
/// project makes it: the tree (the project's folder, its one map), the 30 x 30 field of grass and Link's start in its
/// middle; painting it, undo, redo; "Link starts here" by the right click; a new map by its window (name, size, tiles),
/// its properties changed (its size: its tiles kept), a folder, a map dragged into it with the mouse, copy, rename,
/// delete and their undo; an event on the map; Test here on it (the game's arguments); saved, and the project opened
/// again in a new window as it was saved.
/// </summary>
internal static partial class SelfTest
{
    // every room under a line of the tree
    private static IEnumerable<MapNode> Rooms(MapNode n) => n.Children.SelectMany(c => c.Kind == MapKind.Room ? new[] { c } : Rooms(c));

    private static void Projects(MainWindow w, string folder, string assets, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"projects {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle() { for (int i = 0; i < 800 && (i < 6 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        var g = w.MapGrid;
        void Click(PixelPoint c, MouseButton b = MouseButton.Left) { g.TestMove(c); g.TestButton(b, c); g.TestUp(c); Settle(); }
        T Find<T>(Window win, Func<T, bool> pick) where T : Control => win.GetVisualDescendants().OfType<T>().FirstOrDefault(pick);
        void Press(Button b) { b?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
        Settle();

        // ---------------------------------------------------------------- the empty project as it opens
        var book = w.World;
        Check("an empty project: its kind, its name, one map", w.EmptyProject && book.Name == "My game" && book.Maps.Count == 1, $"{book.Kind} {book.Name} {book.Maps.Count}");
        Check("it opens on its map, \"Field\"", w.OpenNode?.Kind == MapKind.Field && w.OpenNode.Name == "Field", w.OpenNode?.Path);
        var t0 = w.OpenTiles;
        int ground = t0?[0, 0] ?? -1;
        Check("30 x 30 tiles, all the grass of the Light World", t0 != null && t0.GetLength(0) == 30 && t0.GetLength(1) == 30 && t0.Cast<int>().All(v => v == ground), $"{t0?.GetLength(1)}x{t0?.GetLength(0)} ground {ground:X}");
        Check("the tree: the project's folder and its map, no game map", string.Join("|", w.TreeRows) == "My game|Field", string.Join("|", w.TreeRows));
        var start = w.OpenEvents.FirstOrDefault(e => e.Kind == EventKind.GameStart);
        Check("Link's start: the gold star in its middle", start != null && start.X == 15 && start.Y == 15, $"{start?.X},{start?.Y}");
        Snap(w, Path.Combine(folder, "projects_empty.png"));

        w.StartFirstSteps();
        string Guide() { Pump(Task.Delay(320)); return Find<TextBlock>(w, b => b.Name == "FirstEditHint")?.Text ?? ""; }
        Check("guide attached", Guide().Length > 0);
        Snap(w, Path.Combine(folder, "guided.png"));
        // ---------------------------------------------------------------- the palette; painting, undo, redo
        w.ShowTab(SideTab.Place); w.SetZoom(2); Settle();
        w.ShowPalette(false); Settle();
        Check("the palette: the tiles of the area they come from, its objects, people and enemies", w.SectionCount > 0 && w.ObjectCount > 0, $"{w.SectionCount} tile families, {w.ObjectCount} objects");
        w.ChooseTiles(0, new PixelRect(5, 0, 1, 1));
        int brush = w.Brush?[0, 0] ?? -1;
        w.SetTool(PaintTool.Pencil);
        Click(new PixelPoint(3, 3));
        Check("guide offers undo", Guide().Contains("Ctrl+Z"));
        Check("the pencil paints the field", w.OpenTiles[3, 3] == brush && brush != ground, $"{w.OpenTiles[3, 3]:X} brush {brush:X}");
        Pump(w.UndoStep(true)); Settle();
        Check("guide offers redo", Guide().Contains("Ctrl+Y"));
        Check("undo: the grass again", w.OpenTiles[3, 3] == ground);
        Pump(w.UndoStep(false)); Settle();
        string restored = Guide();
        Check("guide offers play after redo", restored.Contains("F9"), restored);
        Press(Find<Button>(w, b => b.Content as string == "End guide" || b.Content as string == "Finish"));
        Check("guide closes", Guide() == "");
        Check("redo: painted again", w.OpenTiles[3, 3] == brush);

        // A real pointer path. A cell is safe to inspect even when Delete
        // is pressed, and changing layers must keep the same map position.
        Button ActionAt(string label) => Find<Button>(w, b => b.IsEffectivelyVisible &&
            (b.Content as string == label || Avalonia.Automation.AutomationProperties.GetName(b) == label));
        bool Docked() => Find<Border>(w, b => b.Name == "MapInspector")?.IsEffectivelyVisible == true;
        var beforeInspect = w.JournalAt;
        var keepBrush = w.Brush;
        w.TestKey(Avalonia.Input.Key.S); Settle();
        Click(new PixelPoint(3, 3));
        Check("Inspect opens beside the map with tile actions", Docked() && ActionAt("Draw with this tile") != null && ActionAt("New event here…") != null);
        Snap(w, Path.Combine(folder, "inspect-tile.png"));
        Press(ActionAt("Pop out"));
        var floating = w.OwnedWindows.OfType<Window>().FirstOrDefault(win => win.Title == "Inspector");
        Check("floating inspector keeps the same tile", !Docked() && floating != null &&
            Find<Button>(floating, b => Avalonia.Automation.AutomationProperties.GetName(b) == "Draw with this tile") != null);
        if (floating != null) Press(Find<Button>(floating, b => b.Content as string == "Dock inspector"));
        Check("dock returns to the same tile", Docked() && ActionAt("Draw with this tile") != null);
        w.TestKey(Avalonia.Input.Key.Delete); Settle();
        Check("inspecting one tile never erases it or changes the brush", w.OpenTiles[3, 3] == brush && w.JournalAt == beforeInspect && w.Brush == keepBrush);
        Press(ActionAt("Inspect upper layer"));
        Check("inspect empty upper layer without sampling transparency", ActionAt("Inspect ground below") != null && ActionAt("Draw with this tile") == null);
        Press(ActionAt("Inspect ground below"));
        Check("switch back to the ground at the same point", ActionAt("Draw with this tile") != null);
        Click(new PixelPoint(15, 15));
        Press(ActionAt("Link starts here"));
        Check("select the event on top of the ground", ActionAt("Play from start") != null && ActionAt("Inspect ground below") != null);
        Snap(w, Path.Combine(folder, "inspect-start.png"));
        Press(ActionAt("Inspect ground below"));
        Click(new PixelPoint(7, 7));
        Press(ActionAt("Reset ground"));
        if (w.Shapes != null) Pump(w.Shapes.Pending);
        Check("ground reset opens the right brush without painting", w.Shapes?.Style == "Reset ground" && !Docked() && w.JournalAt == beforeInspect);
        w.TestKey(Avalonia.Input.Key.Escape); Settle();
        w.TestKey(Avalonia.Input.Key.S); Settle(); Click(new PixelPoint(7, 7));
        Press(ActionAt("Draw with this tile"));
        Check("sampling sets the pencil without applying a change", w.Tool == PaintTool.Pencil && w.Brush[0, 0] == ground && w.JournalAt == beforeInspect && !Docked());
        w.TestKey(Avalonia.Input.Key.F7); Settle();
        Click(new PixelPoint(6, 8));
        Check("empty event cell offers creation, start and test", Docked() && ActionAt("New event here…") != null && ActionAt("Set game start here") != null && ActionAt("Play from here") != null);
        Press(ActionAt("Set game start here"));
        Check("start moved by inspector", w.TestStartText == "1:6,8");
        if (w.JournalAt > beforeInspect) { Pump(w.UndoStep(true)); Settle(); }
        Check("inspector start is one undo step", w.TestStartText == "1:15,15" && w.JournalAt == beforeInspect);
        w.TestKey(Avalonia.Input.Key.F4); Settle();
        Click(new PixelPoint(6, 8));
        Check("hiding the inspector sticks until reopened", !Docked());
        w.TestKey(Avalonia.Input.Key.S); Settle();
        Check("Inspect reopens a hidden inspector", Docked());
        w.TestKey(Avalonia.Input.Key.F5); Settle();
        Check("Inspect stays safe after leaving Events", w.Tool == PaintTool.Select && Docked());
        w.TestKey(Avalonia.Input.Key.F7); Settle();
        Press(ActionAt("Map details"));
        Click(new PixelPoint(4, 6));
        Check("selecting on map returns from map details", ActionAt("Set game start here") != null);
        Press(ActionAt("Hide"));
        w.TestKey(Avalonia.Input.Key.Escape); Settle();

        // ---------------------------------------------------------------- Link starts here (the right click, in the events' layer)
        w.SetLayer(EditLayer.Events); Settle();
        w.SetTool(PaintTool.Select);
        Click(new PixelPoint(5, 6), MouseButton.Right);
        Check("the right click offers \"Link starts here\"", w.LastMenu.Contains("Set Link's start here"), string.Join(", ", w.LastMenu));
        Check("play from the clicked tile", w.LastMenu.Any(x => x.StartsWith("Play from here")));
        w.TestMenuClick("Set Link's start here"); Settle();
        start = w.OpenEvents.FirstOrDefault(e => e.Kind == EventKind.GameStart);
        Check("Link starts on the tile clicked: the star moved", w.TestStartText == "1:5,6" && start?.X == 5 && start?.Y == 6, w.TestStartText);
        Pump(w.UndoStep(true)); Settle();
        Check("undo: the start in the middle again", w.TestStartText == "1:15,15", w.TestStartText);
        Pump(w.UndoStep(false)); Settle();
        w.SetTool(PaintTool.Select);
        g.TestMove(new PixelPoint(5, 6)); g.TestButton(MouseButton.Left, new PixelPoint(5, 6));
        for (int i = 6; i <= 9; i++) { g.TestMove(new PixelPoint(i, i)); Pump(Task.Delay(10)); }
        g.TestUp(new PixelPoint(9, 9)); Settle();
        Check("the S dragged with the mouse: Link starts there", w.TestStartText == "1:9,9", w.TestStartText);
        Pump(w.UndoStep(true)); Settle();
        Check("undo: back on 5,6", w.TestStartText == "1:5,6", w.TestStartText);
        w.SetLayer(EditLayer.Lower); Settle();

        // ---------------------------------------------------------------- a soldier: an event playing the game's sprite (no table of the game's touched)
        int eventsBefore = w.BookModel.Events.Count;
        w.TestBrush(new MainWindow.PlaceBrush(MainWindow.PlaceKind.Sprite, 0x41, "Soldier"));
        Click(new PixelPoint(20, 20));
        var soldier = w.BookModel.Events.LastOrDefault();
        Check("a soldier put: an event on the map with the game's sprite and behavior", w.BookModel.Events.Count == eventsBefore + 1 && soldier?.Map == "map:1" && soldier.Pages[0].Sprite == 0x41 && soldier.Pages[0].GameBehavior && soldier.X == 20,
            $"{soldier?.Map} {soldier?.Pages[0].Sprite:X} at {soldier?.X},{soldier?.Y}");
        Pump(w.UndoStep(true)); Settle();
        Check("undo: no soldier", w.BookModel.Events.Count == eventsBefore);
        w.SetTool(PaintTool.Select);

        // ---------------------------------------------------------------- a new map by its window
        _ = w.NewMapWindow(0); Settle();
        var win = w.MapWindowShown;
        Check("New map: its window", win != null && win.Title == "New map");
        if (win != null)
        {
            Find<TextBox>(win, t => t.Text == "New map").Text = "Forest";
            // Keep this three-map fixture single-sided. Continents exercises the paired default.
            if (Find<CheckBox>(win, c => c.Content as string == "Generate a Dark World map with a two-way portal") is {} pair)
                pair.IsChecked = false;
            var nums = win.GetVisualDescendants().OfType<NumericUpDown>().ToList();
            nums[0].Value = 48; nums[1].Value = 40;
            Press(Find<Button>(win, b => b.Tag is int a && a == 0x00));
            Snap(win, Path.Combine(folder, "projects_newmap.png"));
            Press(Find<Button>(win, b => b.Content as string == "Create"));
        }
        var forest = w.World.Maps.FirstOrDefault(m => m.Name == "Forest");
        Check("Create: the map made, its size and tiles' area", forest != null && forest.Width == 48 && forest.Height == 40 && forest.Look == 0x00, $"{forest?.Width}x{forest?.Height} look {forest?.Look:X}");
        Check("it is open, its tiles 48 x 40", w.OpenNode?.Kind == MapKind.Field && w.OpenNode.Name == "Forest" && w.OpenTiles?.GetLength(1) == 48 && w.OpenTiles.GetLength(0) == 40, w.OpenNode?.Name);
        Check("the tree shows it", w.TreeRows.Contains("Forest"), string.Join("|", w.TreeRows));
        Snap(w, Path.Combine(folder, "projects_forest.png"));

        // ---------------------------------------------------------------- its properties: a smaller size, its tiles kept
        int fid = forest?.Id ?? -1;
        w.ShowPalette(false); Settle();
        w.ChooseTiles(0, new PixelRect(2, 0, 1, 1));
        int fbrush = w.Brush?[0, 0] ?? -1;
        w.SetTool(PaintTool.Pencil);
        Click(new PixelPoint(2, 2));
        int painted = w.OpenTiles[2, 2];
        Check("the forest painted with its own tiles", painted == fbrush && painted != w.OpenTiles[0, 0], $"{painted:X} brush {fbrush:X} ground {w.OpenTiles[0, 0]:X}");
        _ = w.FieldProperties(fid); Settle();
        win = w.MapWindowShown;
        if (win != null)
        {
            win.GetVisualDescendants().OfType<NumericUpDown>().First().Value = 20;
            Press(Find<Button>(win, b => b.Content as string == "OK"));
        }
        Check("Map properties: 20 x 40, the tile painted kept", w.World.Map(fid)?.Width == 20 && w.OpenTiles?.GetLength(1) == 20 && w.OpenTiles[2, 2] == painted, $"{w.World.Map(fid)?.Width} {w.OpenTiles?.GetLength(1)}");
        Pump(w.UndoStep(true)); Settle();
        Check("undo: 48 wide again, the tile still there", w.World.Map(fid)?.Width == 48 && w.OpenTiles?.GetLength(1) == 48 && w.OpenTiles[2, 2] == painted, $"{w.World.Map(fid)?.Width} {w.OpenTiles?.GetLength(1)}");

        // ---------------------------------------------------------------- a folder; the map dragged into it with the mouse
        int fold = w.NewFolder(0); Settle();
        Check("a new folder in the tree", w.TreeRows.Contains("New folder"), string.Join("|", w.TreeRows));
        var from = w.TreeRow("Forest");
        var to = w.TreeRow("New folder");
        if (from != null && to != null)
        {
            var a = from.TranslatePoint(new Point(40, from.Bounds.Height / 2), w).Value;
            var b = to.TranslatePoint(new Point(40, to.Bounds.Height / 2), w).Value;
            w.MouseMove(a); w.MouseDown(a, MouseButton.Left);
            for (int i = 1; i <= 6; i++) { w.MouseMove(new Point(a.X, a.Y + (b.Y - a.Y) * i / 6)); Pump(Task.Delay(10)); }
            w.MouseUp(b, MouseButton.Left); Settle();
        }
        Check("dragged onto the folder: the map is in it", w.World.Map(fid)?.Folder == fold, $"folder {w.World.Map(fid)?.Folder}, the new one {fold}");
        Pump(w.UndoStep(true)); Settle();
        Check("undo: back at the top", w.World.Map(fid)?.Folder == 0);

        // ---------------------------------------------------------------- copy, rename, delete (the tree's menu)
        w.TestTreeMenu("Field");
        Check("the map's menu", w.LastMenu.Take(2).SequenceEqual(new[] { "Open", "Map properties…" }) && w.LastMenu.Contains("Duplicate") && w.LastMenu.Contains("Delete"), string.Join(", ", w.LastMenu));
        w.TestMenuClick("Duplicate"); Settle();
        var copy = w.World.Maps.FirstOrDefault(m => m.Name == "Field (copy)");
        Check("Copy: \"Field (copy)\", its tiles", copy != null && w.FieldTilesNow(copy.Id)[3, 3] == brush, copy?.Name);
        w.TestRenameAnswer = "Plains";
        w.TestTreeMenu("Field (copy)");
        w.TestMenuClick("Rename"); Settle();
        w.TestRenameAnswer = null;
        Check("Rename: \"Plains\"", copy != null && w.World.Map(copy.Id)?.Name == "Plains" && w.TreeRows.Contains("Plains"), string.Join("|", w.TreeRows));
        w.TestTreeMenu("Plains");
        w.TestMenuClick("Delete"); Settle();
        Check("Delete: gone", copy != null && w.World.Map(copy.Id) == null && !w.TreeRows.Contains("Plains"));
        Pump(w.UndoStep(true)); Settle();
        Check("undo: back, with its tiles", copy != null && w.World.Map(copy.Id) != null && w.FieldTilesNow(copy.Id)[3, 3] == brush);

        // ---------------------------------------------------------------- an event on the field; Test here
        var field = FindNode(w, MapKind.Field, 1);
        Pump(w.Open(field)); Settle();
        w.TestNewQuick("person", 4, 4); Pump(w.Open(field)); Settle();
        Check("an event on the field: its map key", w.BookModel.Events.Any(e => e.Map == "map:1" && e.X == 4 && e.Y == 4), string.Join(",", w.BookModel.Events.Select(e => e.Map)));
        string game = Path.Combine(folder, "gameprj");
        if (Directory.Exists(game)) Directory.Delete(game, true);
        Directory.CreateDirectory(game);
        File.WriteAllText(Path.Combine(game, OperatingSystem.IsWindows() ? "Triforge.exe" : "Triforge"), "");
        MainWindow.GameFolderOverride = game;
        ProcessStartInfo started = null;
        var reports = new List<string>();
        w.TestStart = psi => started = psi;
        w.TestReported = why => reports.Add(why);
        void Play() { started = null; reports.Clear(); Pump(w.TestPlay()); for (int i = 0; i < 300 && started == null && reports.Count == 0; i++) Pump(Task.Delay(20)); }
        string args;
        // no start: refused, said
        var kept = w.World.Start;
        w.World.Start = null;
        Play();
        Check("Test play, no map holds Link's start: refused, said (the game not started)", started == null && reports.Count == 1 && reports[0].StartsWith("no map of the project holds Link's start"), string.Join(" | ", reports));
        w.World.Start = new BookStart { Map = 99, X = 1, Y = 1 };
        Play();
        Check("Test play, the start on a map gone: refused, said", started == null && reports.Count == 1 && reports[0].Contains("no longer in the project"), string.Join(" | ", reports));
        w.World.Start = new BookStart { Map = kept.Map, X = 40, Y = 1 };
        Play();
        Check("Test play, the start off its map: refused, said", started == null && reports.Count == 1 && reports[0].Contains("is off the map"), string.Join(" | ", reports));
        w.World.Start = kept;
        Play();
        args = started == null ? "" : string.Join(" ", started.ArgumentList);
        Check("Test play: a new game from the start (the game puts Link on his start tile), no kit, no mod", args.Contains("--TF_TESTHERE=start") && !args.Contains("TF_TESTKIT") && reports.Count == 0
            && !Directory.Exists(Path.Combine(game, "LauncherData", "editor-test", "profile", "Mods")), args);
        File.WriteAllText(Path.Combine(folder, "projects_testplay.txt"), string.Join("\n", started?.ArgumentList ?? (IList<string>)Array.Empty<string>()));
        string testWorld = Path.Combine(game, "LauncherData", "editor-test", "data", WorldBook.FileName);
        Check("the test's copy holds the project's maps", File.Exists(testWorld) && WorldBook.FromJson(File.ReadAllText(testWorld)).Maps.Count == 3);
        w.TestStart = null; w.TestReported = null;
        MainWindow.GameFolderOverride = null;

        // ---------------------------------------------------------------- a dungeon, a house and a cave in the empty project
        var looks = Enumerable.Range(0, 3).Select(k => w.TestLooks(k)).ToList();
        Check("a new place's looks: the game's dungeons, houses and caves (their own maps not in the tree)", looks[0].Count >= 12 && looks[1].Count > 0 && looks[2].Count > 0 && looks.All(l => l.All(x => x.Room > 0)),
            string.Join(" / ", looks.Select(l => l.Count)));
        Pump(w.TestNewPlaceWindow(0)); Settle(); for (int i = 0; i < 150; i++) Pump(Task.Delay(10));
        Snap(w.NewPlaceWindowShown, Path.Combine(folder, "projects_newplace.png")); w.NewPlaceWindowShown.Close(); Settle();
        for (int k = 0; k < 3; k++)
        {
            int room = w.TestMakePlace($"Mine {k}", k, looks[k][0].Room); Settle();
            for (int i = 0; i < 100; i++) Pump(Task.Delay(10));
            w.ShowTab(SideTab.Place); Settle();
            // (its pieces drawn as in the game's room it looks like: the same pictures)
            var like = Engine.RoomLook.Palette(looks[k][0].Room, w.PropsModel.Header(looks[k][0].Room), w.RoomModel.Get(looks[k][0].Room).FloorByte & 15, rockWalls: k == 2, madeHouse: k == 1); Pump(like);   // (a cave made has walls of rock, a house Link's house's graphics)
            int same = w.RoomPieces.Count(p => like.Result.Any(q => q.Family == p.Family && q.Id == p.Id && q.Rgba.AsSpan().SequenceEqual(p.Rgba)));
            Check($"{new[] { "a dungeon", "a house", "a cave" }[k]} made: its room open, the pieces of its style to put", w.OpenNode?.Kind == MapKind.Room && w.OpenId == room && w.RoomPieces.Count(p => p.Here) > 10
                && w.RoomPieces.Count(p => p.Here) == like.Result.Count(p => p.Here) && same == w.RoomPieces.Count,
                $"{room:X3}: {w.RoomPieces.Count(p => p.Here)} pieces of its style, {w.RoomPieces.Count} in all, {same} drawn as in the game's room {looks[k][0].Room:X3}");
            Snap(w, Path.Combine(folder, $"projects_place{k}.png"));
        }
        // ---------------------------------------------------------------- they are the project's: in its folder, Link's start, a way there
        string TreePath(MapNode x) { var l = new List<string>(); for (; x != null; x = x.Parent) l.Insert(0, x.Name); return string.Join(" > ", l); }
        var own = w.Maps.First(x => x.OwnFolder && x.Id == 0);
        Check("the dungeon, the house and the cave are in the project's own folder, none under the original game's", Enumerable.Range(0, 3).All(k => own.Children.Any(c => c.Name == $"Mine {k}"))
            && !w.Maps.Where(x => x != own).SelectMany(Rooms).Any(x => x.Id >= MapCatalog.RoomCount), string.Join(", ", own.Children.Select(c => c.Name)));
        int dungeonRoom = Rooms(own.Children.First(c => c.Name == "Mine 0")).First().Id;
        Pump(w.Open(Rooms(own).First(x => x.Id == dungeonRoom))); Settle();
        for (int i = 0; i < 100; i++) Pump(Task.Delay(10));
        var startBefore = w.World.Start;
        w.SetLayer(EditLayer.Events); w.SetTool(PaintTool.Select); Settle();
        Click(new PixelPoint(16, 40), MouseButton.Right); Settle();
        Check("a made room's right click offers \"Set Link's start here\"", w.LastMenu.Contains("Set Link's start here"), string.Join(", ", w.LastMenu));
        w.TestSetStart(new PixelPoint(0, 0));
        Check("not in a wall", w.World.Start == startBefore || w.World.Start?.Room == null, w.TestStartText);
        w.TestSetStart(new PixelPoint(8, 20)); Settle(); for (int i = 0; i < 50; i++) Pump(Task.Delay(10));
        Check("Link's start in the dungeon: its mark, no problem to test", w.TestStartText == $"r{dungeonRoom:X}:8,20" && w.OpenEvents.Any(x => x.Kind == EventKind.GameStart) && w.StartProblem() == null, w.TestStartText);
        Snap(w, Path.Combine(folder, "projects_startroom.png"));
        Pump(w.UndoStep(true)); Settle();
        Check("undone: the start back on the map", w.World.Start?.Room == null && w.World.Start?.Map == startBefore.Map, w.TestStartText);
        Pump(w.UndoStep(false)); Settle();
        Check("an event's \"Transfer Link\": the dungeon's rooms in the list", w.TestTransferRooms().Any(r => r.Item1 == dungeonRoom && r.Item2.Contains("Mine 0")), string.Join(", ", w.TestTransferRooms().Take(3).Select(r => r.Item2)));
        int into = w.NewFolder(0); Settle();
        w.MoveNode(own.Children.FirstOrDefault(c => c.Name == "Mine 0") ?? w.TreeNode("Mine 0"), into); Settle();
        own = w.Maps.First(x => x.OwnFolder && x.Id == 0);
        Check("the dungeon moved into a folder", Rooms(own.Children.First(c => c.OwnFolder && c.Id == into)).Any(x => x.Id == dungeonRoom), TreePath(Rooms(own).First(x => x.Id == dungeonRoom)));
        Snap(w, Path.Combine(folder, "projects_tree.png"));
        // (the project so far kept aside: played by the game itself, its start in the dungeon)
        string kept2 = Path.Combine(folder, "startroom"); Directory.CreateDirectory(kept2);
        File.Copy(assets, Path.Combine(kept2, "zelda3_assets.dat"), true);
        w.TestWriteInto(Path.Combine(kept2, "zelda3_assets.dat"));
        for (int i = 0; i < 3; i++) { Pump(w.UndoStep(true)); Settle(); }
        Check("all undone: the start as before", w.World.Start?.Room == null, w.TestStartText);
        for (int k = 0; k < 3; k++) { Pump(w.UndoStep(true)); Settle(); }
        Check("the three places undone: gone from the tree", !w.Maps.SelectMany(Rooms).Any(x => x.Id >= MapCatalog.RoomCount));
        Pump(w.Open(field)); Settle();

        // ---------------------------------------------------------------- saved, opened again
        Check("saved", w.Save());
        var saved = WorldBook.Beside(assets);
        var sf = saved.Map(1);
        Check("the file: 3 maps, the tile painted, the start", saved.Maps.Count == 3 && sf != null && sf.GetTiles()[3 * 30 + 3] == brush && saved.Start?.X == 5 && saved.Start?.Y == 6,
            $"{saved.Maps.Count} maps, start {saved.Start?.Map}:{saved.Start?.X},{saved.Start?.Y}");
        var w2 = new MainWindow(new GameDataChoice("A Link to the Past", "", assets)) { Width = 1400, Height = 860 };
        w2.Show();
        Pump(w2.Ready);
        for (int i = 0; i < 100; i++) Pump(Task.Delay(10));
        Check("opened again: on Field, the tile painted, the tree", w2.OpenNode?.Kind == MapKind.Field && w2.OpenTiles?[3, 3] == brush && w2.TreeRows.Contains("Forest") && w2.TreeRows.Contains("Plains"), string.Join("|", w2.TreeRows));
        w2.Close();

        // ---------------------------------------------------------------- the real game made a project: the game's maps and the project's folder
        string real = Path.Combine(folder, "roms", "REAL");
        Directory.CreateDirectory(real);
        File.Copy(assets, Path.Combine(real, "zelda3_assets.dat"), true);
        File.WriteAllText(Path.Combine(real, "rom.json"), "{ \"sha1\": \"REAL\", \"name\": \"Real\", \"label\": \"USA\", \"language\": \"us\", \"builder\": 20 }");
        File.WriteAllText(Path.Combine(real, WorldBook.FileName), "{ \"Version\": 1, \"Kind\": \"Game\", \"Name\": \"My Hyrule\", \"NextMapId\": 1, \"NextFolderId\": 1 }");
        var w3 = new MainWindow(new GameDataChoice("A Link to the Past", "", Path.Combine(real, "zelda3_assets.dat"))) { Width = 1400, Height = 860 };
        w3.Show();
        Pump(w3.Ready);
        for (int i = 0; i < 100; i++) Pump(Task.Delay(10));
        Check("the real game: the game's maps, the project's folder, Link's House open", !w3.EmptyProject && w3.TreeRows.Contains("A Link to the Past") && w3.TreeRows.Contains("My Hyrule") && w3.OpenNode?.Kind == MapKind.Area && w3.OpenNode.Id == 0x2c,
            string.Join("|", w3.TreeRows) + " open " + w3.OpenNode?.Name);
        Check("the map open shown in the tree (its folders opened)", w3.TreeRows.Contains("Light World") && w3.TreeRows.Contains("Link's House"));
        w3.TestTreeClick("Light World"); Settle();
        Check("a click on a folder closes it", !w3.TreeRows.Contains("Link's House"));
        w3.TestTreeClick("Light World"); Settle();
        w3.TestTreeMenu("Link's House");
        Check("a game area's menu: Copy into my maps", w3.LastMenu.Contains("Copy into my maps"), string.Join(", ", w3.LastMenu));
        w3.TestMenuClick("Copy into my maps"); for (int i = 0; i < 100; i++) Pump(Task.Delay(10));
        var mine = w3.World.Maps.FirstOrDefault();
        Check("copied: a map of the project's own with the area's tiles, 32 x 32, open", mine != null && mine.Width == 32 && mine.Look == 0x2c && w3.OpenNode?.Kind == MapKind.Field && w3.TreeRows.Contains(mine.Name),
            $"{mine?.Name} {mine?.Width}x{mine?.Height}");
        Snap(w3, Path.Combine(folder, "projects_real.png"));
        w3.Close();

        Log($"projects: {ok} OK, {failed} FAILED");
    }
}
