using Avalonia;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--ui</c>: the window's look and the one palette, a picture of each state (ui_*.png): the side column's three
/// tabs on Link's House's area (Place, Edit with the door chosen, Map), the story's beginning, the palette searched,
/// things of the palette put on the map (a sprite, a secret, an entrance) and chosen with the arrow, the tiles painted,
/// undone in the order they were done; a room in Place (its pieces), a chest and a sprite put in it, in Map; zoom 1
/// with the grid, the events hidden. On a copy of the game data (nothing saved).
/// </summary>
internal static partial class SelfTest
{
    private static void UiStates(MainWindow w, string folder, Action<string> Log)
    {
        string P(string n) => Path.Combine(folder, $"ui_{n}.png");
        void Settle() { for (int i = 0; i < 400 && (i < 20 || w.RoomBusy); i++) Pump(Task.Delay(25)); }
        var area = Find(w.Maps, MapKind.Area, 0x2c);
        w.Select(area); Pump(w.Open(area)); Settle();
        w.ShowTab(SideTab.Place); Settle(); Snap(w, P("place"));
        Log($"ui: place: {w.PaletteFamilies} families, {w.ObjectCount} objects, {w.SectionCount} headings of tiles");
        w.ShowPalette(false); Settle(); Snap(w, P("place_tiles"));
        w.TestSearch("soldier"); Settle(); Snap(w, P("place_search"));
        Log($"ui: search \"soldier\": {w.PaletteFamilies} families");
        w.TestSearch("");
        w.ShowTab(SideTab.Edit); w.SetTool(PaintTool.Select); Settle();
        var door = w.OpenEvents.FirstOrDefault(e => e.Kind == EventKind.Entrance);
        if (door != null) { w.TestChooseCell(new PixelPoint(door.X, door.Y)); Settle(); }
        Snap(w, P("edit_door"));
        Log($"ui: the door chosen: {w.EditCards} cards in Edit, the line to its room shown: {w.LinkShown}");
        var sprite = w.OpenEvents.FirstOrDefault(e => e.Kind == EventKind.Sprite);
        if (sprite != null) { w.TestChooseCell(new PixelPoint(sprite.X, sprite.Y)); Settle(); Snap(w, P("edit_sprite")); }
        // an event with commands: a question and its answers, right in Edit
        var made = (ScriptRef)w.TestNewScript(9, 19);
        var script = w.BookModel.Events.First(e => e.Id == made.Id);
        script.Name = "Moldorm with the boots";
        script.Pages[0].Sprite = (int)SpriteId.Moldorm;
        var cmds = Triforge.Api.EventCommands.Make("choices");
        cmds[0].T = string.Join('\n', "Want my Pegasus Boots?", "Yes please!", "No thanks");
        script.Pages[0].Commands.AddRange(cmds);
        var list = script.Pages[0].Commands;
        int when2 = list.FindLastIndex(c => c.Op == "when");
        list.InsertRange(when2, new[] { new Triforge.Api.EventCommand { Op = "text", T = "Here you go! Hold A to dash." }, new Triforge.Api.EventCommand { Op = "item", N = new[] { 0x4b } }, new Triforge.Api.EventCommand { Op = "selfswitch", N = new[] { 0, 1 } } });
        list.Insert(list.Count - 1, new Triforge.Api.EventCommand { Op = "text", T = "Suit yourself. I'll be right here..." });
        Pump(w.Open(area)); Settle();
        w.TestChooseCell(new PixelPoint(9, 19)); Settle(); Snap(w, P("edit_script"));
        Log($"ui: the event with commands chosen: {w.EditCards} cards in Edit");
        w.BookModel.Events.RemoveAll(e => e.Id == made.Id);
        Pump(w.Open(area)); Settle();
        w.ShowTab(SideTab.Map); Settle(); Snap(w, P("map"));
        {
            // a setting changed in place: the area's colours (kept, the map drawn again), then put back
            int before = w.PropsModel.Get("kOverworldBgPalettes", 0x2c);
            // (the Map panel lives in the Inspector, a window of its own not opened in the self test: its lists read there)
            IEnumerable<Avalonia.Controls.ComboBox> Lists() => Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(w.InspectorPanel).OfType<Avalonia.Controls.ComboBox>().Where(c => c.IsVisible);
            var box = Lists().ElementAt(1);
            int was = box.SelectedIndex;
            box.SelectedIndex = was == 0 ? 1 : 0; Pump(Task.Delay(2000)); Settle();
            Snap(w, P("map_colours"));
            int after = w.PropsModel.Get("kOverworldBgPalettes", 0x2c);
            box = Lists().ElementAt(1);
            Log($"ui: Map tab, the list found again: {box.SelectedItem} ({Lists().Count()} lists)");
            box.SelectedIndex = was; Log($"ui: Map tab, set back to {box.SelectedIndex} ({box.SelectedItem}): at once {w.PropsModel.Get("kOverworldBgPalettes", 0x2c)}"); Pump(Task.Delay(2000)); Settle();
            Log($"ui: Map tab, colours {before} -> {after} -> {w.PropsModel.Get("kOverworldBgPalettes", 0x2c)}, still on the Map tab: {w.Tab}");
        }
        Pump(w.SetStory(0)); Settle(); Snap(w, P("story_beginning"));
        Log($"ui: story beginning: {w.OpenEvents.Count(e => e.Kind == EventKind.Sprite)} sprites");
        Pump(w.SetStory(1)); Settle();
        int sprites = w.OpenEvents.Count(e => e.Kind == EventKind.Sprite), secrets = w.OpenEvents.Count(e => e.Kind == EventKind.Secret), doors = w.OpenEvents.Count(e => e.Kind == EventKind.Entrance);
        Log($"ui: story middle: {sprites} sprites");

        // things of the palette put: an octorok, a heart under a bush, an entrance; tiles painted between them
        w.ShowTab(SideTab.Place);
        Pump(w.TestPlace(MainWindow.PlaceKind.Sprite, (int)SpriteId.Octorok, new PixelPoint(20, 22))); Settle();
        var tiles = (int[,])w.OpenTiles.Clone();
        w.SetTool(PaintTool.Pencil); w.ChooseObject(0);
        w.MapGrid.TestPress(new PixelPoint(3, 3), false); w.MapGrid.TestRelease(new PixelPoint(3, 3)); Settle();
        bool painted = !SameTiles(tiles, w.OpenTiles);
        Pump(w.TestPlace(MainWindow.PlaceKind.Secret, 6, new PixelPoint(22, 24))); Settle();
        Pump(w.TestPlace(MainWindow.PlaceKind.Entrance, 0, new PixelPoint(24, 26))); Settle();
        // (the door asks where it leads: Link's House, Link in front of its door, the way back made)
        if (w.LinkAsked) { Pump(w.TestLinkPick(0x104)); Settle(); w.TestLinkDone(); Settle(); }
        Snap(w, P("put"));
        Log($"ui: put: sprites {sprites} -> {w.OpenEvents.Count(e => e.Kind == EventKind.Sprite)}, secrets {secrets} -> {w.OpenEvents.Count(e => e.Kind == EventKind.Secret)}, entrances {doors} -> {w.OpenEvents.Count(e => e.Kind == EventKind.Entrance)}, tiles painted: {painted}");
        // chosen with the arrow: the Edit tab shows it
        w.SetTool(PaintTool.Select);
        w.MapGrid.TestPress(new PixelPoint(20, 22), false); w.MapGrid.TestRelease(new PixelPoint(20, 22)); Settle();
        Snap(w, P("chosen_sprite"));
        Log($"ui: the arrow on the octorok: tab {w.Tab}, chosen {w.ChosenEventTitle}");
        // undone in the order done: the entrance, the secret, the tiles, the sprite
        string Counts() => $"{w.OpenEvents.Count(e => e.Kind == EventKind.Sprite)}/{w.OpenEvents.Count(e => e.Kind == EventKind.Secret)}/{w.OpenEvents.Count(e => e.Kind == EventKind.Entrance)}/{(SameTiles(tiles, w.OpenTiles) ? "tiles back" : "painted")}";
        Log($"journal: {w.JournalCount} steps, sessions open: [{w.OpenSessions}]");
        var steps = new List<string> { Counts() };
        for (int i = 0; i < 4; i++) { w.Undo(); Settle(); steps.Add(Counts()); }
        w.Redo(); Settle(); steps.Add(Counts());
        Log("ui: undo x4, redo (sprites/secrets/entrances/tiles): " + string.Join(" -> ", steps));
        w.Undo(); Settle();

        w.ShowTab(SideTab.Place); w.ShowMarks(false); w.SetZoom(1); w.SetGrid(true); Settle(); Snap(w, P("zoom1_grid_noevents"));
        w.ShowMarks(true); w.SetZoom(2); w.SetGrid(false);

        // a room: its pieces; a chest and a soldier put; the arrow on the soldier, then on a wall
        var room = Find(w.Maps, MapKind.Room, 0x12);
        w.Select(room); Pump(w.Open(room)); Settle();
        w.ShowTab(SideTab.Place); Settle(); Snap(w, P("room_place"));
        Log($"ui: room place: {w.PaletteFamilies} families");
        int chests = w.OpenEvents.Count(e => e.Kind == EventKind.Chest), roomSprites = w.OpenEvents.Count(e => e.Kind == EventKind.Sprite);
        Pump(w.TestPlace(MainWindow.PlaceKind.Chest, 0, new PixelPoint(30, 40))); Settle();
        Pump(w.TestPlace(MainWindow.PlaceKind.Sprite, (int)SpriteId.GreenSwordSoldier, new PixelPoint(20, 44))); Settle();
        Log($"ui: room put: chests {chests} -> {w.OpenEvents.Count(e => e.Kind == EventKind.Chest)}, sprites {roomSprites} -> {w.OpenEvents.Count(e => e.Kind == EventKind.Sprite)}");
        w.SetTool(PaintTool.Select);
        w.MapGrid.TestPress(new PixelPoint(20, 44), false); w.MapGrid.TestRelease(new PixelPoint(20, 44)); Settle();
        Snap(w, P("room_chosen_sprite"));
        Log($"ui: room arrow on the soldier: {w.ChosenEventTitle}");
        w.MapGrid.TestPress(new PixelPoint(2, 30), false); w.MapGrid.TestRelease(new PixelPoint(2, 30)); Settle();
        Snap(w, P("room_chosen_piece"));
        Log($"ui: room arrow on a wall: {w.ChosenRoomItem?.Name ?? "nothing"}");
        w.Undo(); Settle(); w.Undo(); Settle();
        Log($"ui: room undone twice: chests {w.OpenEvents.Count(e => e.Kind == EventKind.Chest)}, sprites {w.OpenEvents.Count(e => e.Kind == EventKind.Sprite)}");
        w.ShowTab(SideTab.Map); Settle(); Snap(w, P("room_map"));
        // Test here: the copy and the game's arguments (the game itself not started)
        {
            System.Diagnostics.ProcessStartInfo started = null;
            w.TestStart = psi => started = psi;
            w.LastHover = new PixelPoint(20, 44);
            var tt = w.TestHere(); Pump(tt); bool ok = tt.Result;
            string at = started == null ? "" : string.Join(" ", started.ArgumentList.Where(a => a.StartsWith("--TF_")));
            string data = w.TestArgs.Count > 3 ? w.TestArgs[3] : "";
            Log($"ui: Test here in the room: {(ok ? "ready" : "NOT READY (no game beside the editor)")} {at}; copy written: {File.Exists(data)}, events beside it: {File.Exists(Path.ChangeExtension(data, null) + ".events.json") || Directory.GetFiles(Path.GetDirectoryName(data) ?? ".").Length > 1}");
            w.TestStart = null; w.LastHover = null;
        }
        // Go to a map: the worlds, the dungeons, a search; a click on a card opens its map
        foreach (var (tab, name) in new[] { ("Light World", "light"), ("Dark World", "dark"), ("Dungeons", "dungeons"), ("Houses & Caves", "houses") })
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Pump(w.TestBrowser(tab)); Settle(); Snap(w, P("browser_" + name));
            Log($"ui: Go to a map, {tab}: {w.ThumbCount} pictures drawn so far ({sw.ElapsedMilliseconds} ms)");
        }
        Pump(w.TestBrowser("Dungeons", "eastern")); Settle(); Snap(w, P("browser_search"));
        w.CloseBrowser();
        w.ShowTab(SideTab.Place); Settle();
    }

    private static bool SameTiles(int[,] a, int[,] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        return a.Cast<int>().SequenceEqual(b.Cast<int>());
    }
}
