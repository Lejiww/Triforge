using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--rooms3d</c> (the plan's phase 3.D): the dungeon whole - from a room to the one beside it (the pills on the map's
/// edges, Ctrl+arrows), a room cleared and put back as the game has it. Checked (OK / FAILED), pictures.
/// </summary>
internal static partial class SelfTest
{
    private static int Distinct(Picture p)
    {
        if (p == null) return 0;
        var s = new HashSet<uint>();
        for (int i = 0; i + 3 < p.Bgra.Length; i += 4 * 97) s.Add(BitConverter.ToUInt32(p.Bgra, i));
        return s.Count;
    }

    private static void Rooms3D(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"rooms3d {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle() { for (int i = 0; i < 800 && (i < 6 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        string P(string name) => Path.Combine(folder, "rooms3d_" + name + ".png");
        // (what is seen: the Inspector's panel first, a window of its own that a test never shows, then the window's own)
        IEnumerable<T> Seen<T>() where T : Control => Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(w.InspectorPanel).OfType<T>().Concat(w.GetVisualDescendants().OfType<T>().Where(c => c.IsEffectivelyVisible));
        T Tip<T>(string start) where T : Control => Seen<T>().FirstOrDefault(c => ToolTip.GetTip(c) is string s && s.StartsWith(start));
        void Press(Button b) { b?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
        var ro = w.RoomModel;
        void Ready() { for (int i = 0; i < 600 && (w.RoomItems.Count == 0 || w.RoomBusy); i++) Pump(Task.Delay(10)); Settle(); }
        void OpenRoom(int id)
        {
            var node = Find(w.Maps, MapKind.Room, id);
            w.Select(node); Pump(w.Open(node)); Ready();
            w.SetTool(PaintTool.Select); w.FitMap(); Settle();
        }

        // ---------------------------------------------------------------- the rooms beside
        OpenRoom(0xc9);
        w.SetEdgePills(true); Settle();   // (View > The maps beside, named on the edges: not shown until asked)
        string up = w.EdgeText(0);
        var north = Find(w.Maps, MapKind.Room, 0xb9);
        Check("the room above on the same floor named on the top edge", up != null && up.Contains(north.Name), up ?? "none");
        Snap(w, P("edges"));
        w.TestKey(Avalonia.Input.Key.Up, KeyModifiers.Control); Ready();
        Check("Ctrl+↑ opens it", w.OpenId == 0xb9, $"{w.OpenId:X3}");
        Check("from there, the bottom edge names the room left", w.EdgeText(1)?.Contains(Find(w.Maps, MapKind.Room, 0xc9).Name) == true, w.EdgeText(1) ?? "none");
        w.TestNeighbour(1); Ready();
        Check("its pill opens it", w.OpenId == 0xc9);
        int shown = Enumerable.Range(0, 4).Count(s => w.EdgeText(s) != null);
        w.SetEdgePills(false); Settle();
        var area = Find(w.Maps, MapKind.Area, 0x2c);
        w.Select(area); Pump(w.Open(area)); Settle();
        Check("no pills on an area", Enumerable.Range(0, 4).All(s => w.EdgeText(s) == null), $"(the room had {shown})");

        // ---------------------------------------------------------------- cleared, put back
        OpenRoom(0xa9);
        w.ShowTab(SideTab.Map); Settle();
        var shape0 = ro.Get(0xa9).Clone();
        var sprites0 = w.RoomEventsModel.Sprites(0xa9).ToList();
        var chests0 = w.RoomEventsModel.ChestsOf(0xa9).ToList();
        Check("the room's own room card", Tip<Button>("Its pieces, sprites") != null && Tip<Button>("The room as the game has it") != null);
        Press(Tip<Button>("Its pieces, sprites"));
        var cleared = ro.Get(0xa9);
        Check("cleared: no pieces, no sprites, no blocks or torches; its doors kept",
            cleared.Objects.All(l => l.Count == 0) && w.RoomEventsModel.Sprites(0xa9).Count == 0 && cleared.Blocks.Count + cleared.Torches.Count == 0
            && Enumerable.Range(0, 3).All(l => cleared.Doors[l].SequenceEqual(shape0.Doors[l])), $"{w.RoomEventsModel.Sprites(0xa9).Count} sprites");
        Check("one step to undo, named", w.UndoLabel(true)?.Contains("cleared") == true, w.UndoLabel(true));
        Snap(w, P("cleared"));
        w.UndoStep(true); Settle();
        Check("undone: as it was", ro.Get(0xa9).SameAs(shape0) && w.RoomEventsModel.Sprites(0xa9).SequenceEqual(sprites0));
        // changed twice, then put back as the game has it
        Press(Tip<Button>("Its pieces, sprites"));
        Press(Tip<Button>(RoomTemplates.LayoutNames[1]));
        Press(Tip<Button>("The room as the game has it"));
        for (int i = 0; i < 300 && !ro.Get(0xa9).SameAs(shape0); i++) Pump(Task.Delay(10));
        Settle();
        Check("back to the original: its pieces, doors, shape, sprites, chests", ro.Get(0xa9).SameAs(shape0)
            && w.RoomEventsModel.Sprites(0xa9).SequenceEqual(sprites0) && w.RoomEventsModel.ChestsOf(0xa9).SequenceEqual(chests0));
        Check("one step to undo, named", w.UndoLabel(true)?.Contains("back to the original") == true, w.UndoLabel(true));
        w.UndoStep(true); Settle();
        Check("undone: cleared and in two halves again", ro.Get(0xa9).Objects.All(l => l.Count == 0) && w.TestLayout == 1);
        w.UndoStep(true); Settle();
        w.UndoStep(true); Settle();
        Check("undone again: as it was", ro.Get(0xa9).SameAs(shape0));

        // ---------------------------------------------------------------- the floor plan
        OpenRoom(0xc9);
        w.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Avalonia.Input.Key.Tab, Source = w.MapGrid });
        Settle();
        var plan = w.PlanControl;
        var floor1 = MapCatalog.FloorOf[0xc9];
        int expected = MapCatalog.FloorOf.Count(p => p.Value == floor1);
        Check("Tab: the floor plan, the floor's rooms", w.PlanShown && plan.Rooms.Count == expected, $"{plan.Rooms.Count} of {expected}");
        for (int i = 0; i < 1500 && plan.Rooms.Any(r => r.Picture == null); i++) Pump(Task.Delay(10));
        Check("each drawn by the game", plan.Rooms.All(r => r.Picture != null));
        Check("at their places on the game's grid", plan.Rooms.All(r => r.X == (r.Id & 15) && r.Y == r.Id >> 4));
        var c9 = plan.Rooms.First(r => r.Id == 0xc9);
        Check("the doors between rooms that touch (the entrance's to the room above)", c9.Doors.Any(d => d.Side == 0) && plan.Rooms.Sum(r => r.Doors.Count) >= 4, $"{plan.Rooms.Sum(r => r.Doors.Count)} doors");
        var withWay = plan.Rooms.FirstOrDefault(r => r.Ways.Count > 0);
        Check("stairs to the other floors marked", withWay != null, withWay == null ? "none" : $"{withWay.Name}: {withWay.Ways[0].Text}");
        Snap(w, P("plan"));
        if (withWay != null)
        {
            int to = withWay.Ways[0].ToFloor;
            var rr = plan.PlaceRect(withWay.X, withWay.Y);
            plan.Press(new Point(rr.Right - 12, rr.Y + 14)); Settle();
            Check("a click on its badge: that floor", w.PlanFloor == to && plan.Rooms.All(r => MapCatalog.FloorOf[r.Id].Floor == to), $"floor {w.PlanFloor}");
            for (int i = 0; i < 1500 && plan.Rooms.Any(r => r.Picture == null); i++) Pump(Task.Delay(10));
            Snap(w, P("plan_other_floor"));
        }
        var some = plan.Rooms[plan.Rooms.Count / 2];
        var sr = plan.PlaceRect(some.X, some.Y);
        plan.Press(sr.Center); Ready();
        Check("a click on a room: it opens, the plan goes", !w.PlanShown && w.OpenId == some.Id, $"{w.OpenId:X3}");
        w.TestTogglePlan(); Settle();
        w.TestKey(Avalonia.Input.Key.Escape); Settle();
        Check("Esc: back to the room", !w.PlanShown);
        var house = Find(w.Maps, MapKind.Room, 0x104);
        if (house != null && !MapCatalog.FloorOf.ContainsKey(0x104)) { OpenRoom(0x104); w.TestTogglePlan(); Settle(); Check("a room on no floor: no plan, said", !w.PlanShown && w.StateText.Contains("no floor plan"), w.StateText); }

        // ---------------------------------------------------------------- places of the game data's own
        var looks = w.TestLooks(0);
        Check("a new dungeon's looks: the game's dungeons", looks.Count >= 10, string.Join(", ", looks.Take(4).Select(l => l.Name)));
        Check("a house's and a cave's looks", w.TestLooks(1).Count > 0 && w.TestLooks(2).Count > 0, $"{w.TestLooks(1).Count} / {w.TestLooks(2).Count}");
        int eastern = looks.FirstOrDefault(l => l.Name.Contains("Eastern")).Room;
        int first = w.TestMakePlace("Test Keep", 0, eastern);
        Ready();
        Check("a new dungeon: its first room past the game's, open", first >= 0x200 && w.OpenId == first && w.PlaceCount == 1, $"{first:X3}, open {w.OpenId:X3}");
        var keepNode = Find(w.Maps, MapKind.Room, first);
        Check("in the tree, in the project's own folder: Test Keep › 1F › Entrance", keepNode?.Path == "Test Keep > 1F > Entrance" && keepNode.Parent.Parent.Parent is { OwnFolder: true, Id: 0 }, keepNode?.Path ?? "none");
        Check("drawn by the game (its walls in Eastern Palace's look)", w.OpenPicture?.Picture != null && Distinct(w.OpenPicture.Picture) > 8, $"{Distinct(w.OpenPicture?.Picture)} colours");
        Check("one step to undo, named", w.UndoLabel(true)?.Contains("New dungeon: Test Keep") == true, w.UndoLabel(true));
        Snap(w, P("place_first_room"));
        w.UndoStep(true); Settle();
        Check("undone: no place, no room", w.PlaceCount == 0 && !w.RoomModel.Has(first) && Find(w.Maps, MapKind.Room, first) == null);
        w.UndoStep(false); Settle();
        Check("done again", w.PlaceCount == 1 && w.RoomModel.Has(first) && Find(w.Maps, MapKind.Room, first) != null);
        OpenRoom(first);
        int place = w.PlaceIdOf(first);
        // the plan: the empty places around, a new room
        w.TestTogglePlan(); Settle();
        Check("its floor plan: its room and the empty places around it", w.PlanShown && plan.Rooms.Count == 1 && plan.EmptyPlaces.Count == 4, $"{plan.Rooms.Count} room(s), {plan.EmptyPlaces.Count} empty");
        var er = plan.PlaceRect(8, 7);
        plan.Press(er.Center); Settle();
        Check("a click on an empty place: what the room starts as", w.NewRoomAsked);
        Snap(w, P("place_new_room_asked"));
        int east = w.TestMakeRoom(8, 7, 2);   // a corridor across
        for (int i = 0; i < 1500 && plan.Rooms.Any(r => r.Picture == null); i++) Pump(Task.Delay(10));
        Check("the room made beside, on the plan", east == first + 1 && plan.Rooms.Count == 2 && !w.NewRoomAsked, $"{east:X3}");
        Check("doors between them, in the middle of the walls they share", ro.Get(first).Doors.SelectMany(d => d).Any(d => ((int)d.Side & 3) == 3) && ro.Get(east).Doors.SelectMany(d => d).Any(d => ((int)d.Side & 3) == 2)
            && plan.Rooms.Sum(r => r.Doors.Count) == 2, $"{plan.Rooms.Sum(r => r.Doors.Count)} doors on the plan");
        Check("its pieces: the corridor's", ro.Get(east).Objects[0].Count > 0);
        int south = w.TestMakeRoom(7, 8, 0, first);   // a copy of the first room
        for (int i = 0; i < 1500 && plan.Rooms.Any(r => r.Picture == null); i++) Pump(Task.Delay(10));
        var copy = ro.Get(south);
        Check("a copy of a room beside: its pieces, and a door to it", south == first + 16 && copy.Objects[0].SequenceEqual(ro.Get(first).Objects[0]) && copy.Doors.SelectMany(d => d).Any(d => ((int)d.Side & 3) == 0), $"{south:X3}");
        Snap(w, P("place_plan"));
        int f2 = w.TestAddFloor(place, true);
        for (int i = 0; i < 1500 && plan.Rooms.Any(r => r.Picture == null); i++) Pump(Task.Delay(10));
        Check("a floor above: shown, with a room at the same place", f2 == 1 && w.PlanFloor == 1 && plan.Rooms.Count == 1 && (plan.Rooms[0].Id & 0xff) == (first & 0xff) && (plan.Rooms[0].Id >> 8) != (first >> 8), $"floor {f2}, {plan.Rooms.FirstOrDefault()?.Id:X3}");
        Snap(w, P("place_floor_2f"));
        w.TestTogglePlan(); Settle();
        // a room's name, the boss's room, a room deleted
        OpenRoom(east);
        w.ShowTab(SideTab.Map); Settle();
        Check("a room made: its card (name, boss, delete)", Tip<TextBox>("The room's name") != null && Tip<Button>("The room taken away") != null);
        w.TestRenameRoom(east, "Long hall");
        Check("renamed: the tree says it", Find(w.Maps, MapKind.Room, east)?.Name == "Long hall");
        w.TestSetBoss(place, east);
        Check("the boss's room", w.BossOf(place) == east);
        Snap(w, P("place_room_card"));
        w.TestDeleteRoom(east); Ready();
        Check("deleted: gone, the door that led to it too", !ro.Has(east) && !ro.Get(first).Doors.SelectMany(d => d).Any(d => ((int)d.Side & 3) == 3) && w.BossOf(place) == -1);
        w.UndoStep(true); Settle();
        Check("undone: back with its door and its name", ro.Has(east) && ro.Get(first).Doors.SelectMany(d => d).Any(d => ((int)d.Side & 3) == 3) && Find(w.Maps, MapKind.Room, east)?.Name == "Long hall" && w.BossOf(place) == east);
        // stairs and holes: where they lead, in plain words
        int upper = ro.Extras.First(r => (r >> 8) != (first >> 8));
        OpenRoom(first);
        w.TestPut(w.RoomPieces.First(p => p.Family == 2 && p.Id == 0x2d), new PixelPoint(30, 12), 0); Ready();
        w.ShowTab(SideTab.Map); Settle();
        var st = w.TestStairs;
        Check("stairs put: the game numbers them, the card names them", st.Count == 1 && Tip<ComboBox>("Where these stairs lead") != null, string.Join(" ", st));
        OpenRoom(upper);
        w.TestPut(w.RoomPieces.First(p => p.Family == 2 && p.Id == 0x2e), new PixelPoint(30, 12), 0); Ready();
        Check("stairs down in the room above", w.TestStairs.Count == 1);
        OpenRoom(first);
        Pump(w.TestSetWay(first, st[0].Slot, upper)); Settle();
        Check("its stairs lead to the room above, and that room's back here", w.TestWayOf(first, st[0].Slot) == upper && w.TestWayOf(upper, 1) == first, $"{w.TestWayOf(first, st[0].Slot):X3} / {w.TestWayOf(upper, 1):X3}");
        Check("one step to undo", w.UndoLabel(true)?.Contains("lead to") == true, w.UndoLabel(true));
        Snap(w, P("place_ways"));
        w.TestTogglePlan(); Settle();
        for (int i = 0; i < 1500 && plan.Rooms.Any(r => r.Picture == null); i++) Pump(Task.Delay(10));
        Check("on the plan: ▲ 2F", plan.Rooms.Any(r => r.Id == first && r.Ways.Any(x => x.Text == "▲ 2F")), string.Join(",", plan.Rooms.SelectMany(r => r.Ways.Select(x => x.Text))));
        Snap(w, P("place_plan_ways"));
        w.TestTogglePlan(); Settle();
        // a pit in Room 2, falling to a floor below
        int below = w.TestAddFloor(place, false);
        int lower = ro.Extras.First(r => !new[] { first >> 8, upper >> 8 }.Contains(r >> 8));
        w.TestTogglePlan(); Settle();
        OpenRoom(east);
        w.TestPut(w.RoomPieces.First(p => p.Family == 1 && p.Id == 0xa4), new PixelPoint(28, 28), 0); Ready();
        w.ShowTab(SideTab.Map); Settle();
        Check("a pit: its holes' row", w.TestPits && Tip<ComboBox>("The room Link falls to") != null);
        Pump(w.TestSetWay(east, 0, lower)); Settle();
        Check("its holes lead to the floor below", below == -1 && w.TestWayOf(east, 0) == lower, $"{w.TestWayOf(east, 0):X3}");
        w.UndoStep(true); Settle();
        Check("undone: nowhere", w.TestWayOf(east, 0) == -1);
        w.UndoStep(false); Settle();

        // saved beside the game data, read back the same; the game takes its rooms
        string before = w.TestRoomsJson;
        bool saved = w.Save();
        string file = Path.Combine(folder, "roms", "TEST", Triforge.Modding.RoomBook.FileName);
        var back = File.Exists(file) ? Triforge.Modding.RoomBook.FromJson(File.ReadAllText(file)) : null;
        Check("saved beside the game data (zelda3_rooms.json): read back the same", saved && back != null && back.ToJson() == before, $"{back?.Rooms.Count} rooms");
        bool same = back != null && back.Rooms.All(r =>
        {
            var d = r.Definition();
            return Convert.ToHexString(d.EncodeData(out _)) == r.Data && d.Header.SequenceEqual(Convert.FromHexString(r.Header));
        });
        Check("each room as the game reads it: the same bytes", same);
        // a new place's window
        _ = w.TestNewPlaceWindow(0); Settle();
        var npw = w.NewPlaceWindowShown;
        for (int i = 0; i < 300; i++) Pump(Task.Delay(10));
        if (npw != null) { Snap(npw, P("place_window")); npw.Close(); }
        Check("the new place window", npw != null);
        Pump(w.TestBrowser("Dungeons")); Settle();
        Snap(w, P("place_browser"));
        w.CloseBrowser();
        int madeBefore = w.MadeRoomCount;
        w.TestDeletePlace(place); Settle();
        Check("a place deleted: all its rooms", w.PlaceCount == 0 && w.MadeRoomCount == 0 && !ro.Has(first));
        w.UndoStep(true); Settle();
        Check("undone: all back", w.PlaceCount == 1 && w.MadeRoomCount == madeBefore && ro.Has(first), $"{w.MadeRoomCount} rooms");

        Log($"rooms3d: {ok} OK, {failed} FAILED of {n}");
    }
}
