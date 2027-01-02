using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    /// <summary>--findtool: "Find a tool" finds every tool by its name, its old name and other editors' words, and does it from any page.</summary>
    private static void FindToolTest(MainWindow w, string folder, Action<string> log)
    {
        void Check(string name, bool ok, string more = "") => log($"find a tool: {(ok ? "PASS" : "FAIL")} {name}{(more.Length > 0 ? $" ({more})" : "")}");
        void Settle(int ms = 250) => Pump(Task.Delay(ms));
        var field = FindNode(w, MapKind.Field, 1);
        w.Select(field); Pump(w.Open(field)); Settle(400);

        // ---- every other word belongs to something there is
        var all = w.Findings.ToList();
        var lost = MainWindow.OtherWords.Keys.Where(k => all.All(f => f.Name != k)).ToList();
        Check("every entry of the word list names a tool", lost.Count == 0, string.Join(", ", lost));
        var twice = all.Where(f => f.Rank >= 0).GroupBy(f => f.Name).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        Check("no tool is listed twice", twice.Count == 0, string.Join(", ", twice));
        log($"find a tool: {all.Count} entries");

        // ---- what people type (an old name, another program's word, a whole sentence, a typing mistake) and what must be among the first three
        foreach (var (query, want) in new[]
        {
            ("tileset", "Tiles"), ("tile set", "Tiles"), ("stamp", "Tiles"), ("stamp", "Make a stamp"), ("chipset", "Tiles"), ("import tileset", "Add a tileset"), ("second tileset", "Add a tileset"), ("how do i add a tileset", "Add a tileset"),
            ("paint", "Terrain"), ("build", "Buildings"), ("place events", "Events"), ("campaign", "Story"), ("learn", "Editor guide"), ("native+", "Allowed: Vanilla+"), ("expanded", "Allowed: All tiles"),
            ("bucket", "Fill"), ("eyedropper", "Pick a tile from the map"), ("flip", "Mirror the chosen tiles left and right"), ("flip vertical", "Mirror the chosen tiles top and bottom"), ("rubber", "Eraser"), ("autotile", "Terrain"),
            ("replace all", "Replace all equal tiles"), ("replace tile", "Replace all equal tiles"), ("passage", "Walls and water of a tileset"), ("collision", "Walls and water of a tileset"), ("make a wall solid", "Walls and water of a tileset"),
            ("warp", "Door or travel"), ("teleport", "Door or travel"), ("make a door to another map", "Door or travel"), ("npc", "People"), ("person who talks", "Person"), ("monster", "Enemies"), ("enemys", "Enemies"), ("chest", "Treasure chest"),
            ("new map", "New map"), ("resize map", "Map properties"), ("map size", "Map properties"), ("copy map", "Duplicate this map"), ("playtest", "Test play"), ("run", "Test play"), ("export my game", "Share my game"), ("publish", "Share my game"),
            ("errors", "Check my game for problems"), ("backup", "Go back to an earlier save"), ("shortcuts", "Keys"), ("theme", "Look"), ("bigger text", "Interface size"), ("scratch canvas", "Scratchpad"), ("map focus", "Hide panels"),
            ("dock", "Save this layout as"), ("reset layout", "Reset workspace layout"), ("workspace", "Save this layout as"), ("pin", "Pin every panel"), ("lake", "Lake"), ("water", "Walls and water of a tileset"), ("river", "Lake"), ("village", "Generate: Village"),
            ("songs", "Database: Music"), ("overworld", "World Overview"), ("variables", "Variables"), ("dialogue", "Game texts"), ("walk behind", "Link walks behind it"), ("priority", "Link walks behind it"), ("parallax", "Layers"), ("undo", "Undo"), ("kakariko", "Kakariko"),
            ("attack", "Attack planner"), ("bullets", "Attack planner"), ("boss fight", "Attack planner"), ("attack presets", "Ready attacks and plans"), ("test enemy", "Try an enemy in the game"),
            ("recangle", "Rectangle"), ("tilset", "Tiles"),
        })
        {
            var found = MainWindow.Find(all, query).Take(3).Select(x => x.Found.Name).ToList();
            Check($"\"{query}\"", found.Contains(want), $"{string.Join(" | ", found)}");
        }
        Check("nonsense finds nothing", !MainWindow.Find(all, "xqzzv").Any());

        // ---- the box itself
        w.TestKey(Avalonia.Input.Key.K, KeyModifiers.Control); Settle(300);
        Check("Ctrl+K opens it, with what one needs first", w.FindToolOpen && w.FindingsShown.Count == 10, $"{w.FindingsShown.Count}");
        SnapFind(w, Path.Combine(folder, "find-empty.png"));
        w.FindToolText.Text = "stamp"; Settle();
        SnapFind(w, Path.Combine(folder, "find-stamp.png"));
        w.FindToolText.Text = "xqzzv"; Settle();
        SnapFind(w, Path.Combine(folder, "find-nothing.png"));
        void Press(Key k) { w.FindToolText.RaiseEvent(new KeyEventArgs { Key = k, RoutedEvent = InputElement.KeyDownEvent, Source = w.FindToolText }); Settle(); }
        void Go(string query, int down = 0)
        {
            if (!w.FindToolOpen) w.OpenFindTool();
            w.FindToolText.Text = query; Settle(100);
            for (int i = 0; i < down; i++) Press(Avalonia.Input.Key.Down);
            Press(Avalonia.Input.Key.Enter); Pump(w.FindAction); Settle(400);
        }
        Go("eyedropper");
        Check("Enter does it: the tool to pick a tile", !w.FindToolOpen && w.Tool == PaintTool.Pick, w.Tool.ToString());
        Go("place events");
        Check("the tab Events", w.EventMode.IsChecked == true);
        Go("bucket");
        Check("a drawing tool out of the events: first to Tiles", w.StampMode.IsChecked == true && w.Tool == PaintTool.Fill, w.Tool.ToString());
        Go("walk behind");
        Check("a switch above the map", w.StateText.Length > 0 && w.StampMode.IsChecked == true, w.StateText);
        Go("recently used");
        Check("a tab of the palette", w.TestTab == "recent", w.TestTab);
        Go("lake");
        Check("a brush of Terrain", w.PaintMode.IsChecked == true, w.StateText);
        Go("warp");
        Check("a thing to put on the map", w.EventMode.IsChecked == true && w.Placing?.Name == "Door or travel", w.Placing?.Name ?? "-");
        Go("overworld");
        Check("a page", w._overview != null);
        Go("tileset");
        Check("from another page back to the map", w._overview == null && w.StampMode.IsChecked == true);
        Go("map focus");
        Go("map focus");
        Go("scratch canvas");
        Go("grid");
        Check("lines of the menus", w.MapGrid.ShowGrid);
        Go("kakariko"); Settle(600);
        Check("a map by its name", w.OpenNode?.Name?.Contains("Kakariko") == true, w.OpenNode?.Name ?? "-");
        string tab = null;
        w.TestDatabaseWindow = db => { db.Show(); Settle(1200); tab = db.GetVisualDescendants().OfType<ToggleButton>().FirstOrDefault(b => b.Name == "EnemyAttacksTab")?.IsChecked == true ? "Attacks" : db.TestPage; Snap(db, Path.Combine(folder, "find-attacks.png")); db.Close(); };
        Go("attack planner"); w.TestDatabaseWindow = null;
        Check("the enemies at their tab Attacks", tab == "Attacks", tab ?? "-");
        w.OpenFindTool(); Settle(); Press(Avalonia.Input.Key.Escape);
        Check("Escape closes it", !w.FindToolOpen);
        log("find a tool: done");
    }

    // the window with the list under the box (a popup is a picture of its own)
    private static void SnapFind(MainWindow w, string path) => Snap(w, path);
}
