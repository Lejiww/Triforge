using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.ZeldaGame;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void EventTransferEditorTest(MainWindow w, string folder, Action<string> log)
    {
        int passed = 0;
        var failures = new List<string>();
        void Check(bool ok, string label)
        {
            log($"{(ok ? "PASS" : "FAIL")} Event transfers · {label}");
            if (ok) passed++; else failures.Add(label);
        }
        void Settle() => Pump(Task.Delay(65));
        static T Named<T>(EventWindow win, string name) where T : Control =>
            win.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
        static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        static string Arrival(EventWindow win) => Named<TextBlock>(win, "TransferArrival").Text;
        static PixelPoint Shown(EventWindow win) => new((int)Named<NumericUpDown>(win, "TransferX").Value.Value,
            (int)Named<NumericUpDown>(win, "TransferY").Value.Value);
        void Select(EventWindow win, string name, int id)
        {
            var box = Named<ComboBox>(win, name);
            win.TestChoiceIds.TryGetValue(box, out var ids);
            int ix = Array.IndexOf(ids, id);
            if (ix < 0) throw new InvalidOperationException($"Missing {id} from {name}");
            box.SelectedIndex = ix; Settle();
        }
        EventMapPreview Loaded(EventWindow win)
        {
            var map = Named<EventMapPreview>(win, "TransferMap");
            for (int i = 0; i < 100 && map.Map == null; i++) Settle();
            if (map.Map == null) throw new InvalidOperationException(Named<TextBlock>(win, "TransferMapStatus").Text);
            return map;
        }
        void Pick(EventWindow win, PixelPoint tile)
        {
            var map = Loaded(win);
            map.BringIntoView(); Settle();
            var at = map.PointAt(tile);
            if (map.TileAt(at) != tile) throw new InvalidOperationException($"Destination tile {tile} is outside the picture");
            var point = map.TranslatePoint(at, win)!.Value;
            win.MouseMove(point); win.MouseDown(point, MouseButton.Left); win.MouseUp(point, MouseButton.Left); Settle();
        }

        int small = w.MakeField("Courtyard", 0, 20, 16, 0x2c);
        int big = w.MakeField("Orchard", 0, 48, 38, 0x2c);
        int room = w.TestMakePlace("Gatehouse", 1, w.TestLooks(1)[0].Room);
        Settle();
        var artTile = new PixelPoint(5, 5);
        var source = Find(w.Maps, MapKind.Field, big);
        var court = Find(w.Maps, MapKind.Field, small);
        Pump(w.Open(court));
        int borrowedTile = BookMap.Keep(0x18, 113);
        w.SetLayer(EditLayer.Upper); w.TestSetBrush(new[,] { { borrowedTile } }); w.SetTool(PaintTool.Pencil);
        w.MapGrid.TestPress(artTile, false); w.MapGrid.TestRelease(artTile); Settle();
        Pump(w.Open(source)); Pump(w.Open(court));
        int[] ReadTile(WriteableBitmap picture)
        {
            var pixels = new int[256];
            using var data = picture.Lock();
            for (int y = 0; y < 16; y++)
                System.Runtime.InteropServices.Marshal.Copy(data.Address + (artTile.Y * 16 + y) * data.RowBytes + artTile.X * 64, pixels, y * 16, 16);
            return pixels;
        }
        var ground = ReadTile(w.MapGrid.Bitmap);
        var top = new int[256];
        for (int i = 0; i < 50 && top.All(c => (uint)c >> 24 == 0); i++)
        {
            Settle();
            if (w.MapGrid.Upper is WriteableBitmap bitmap) top = ReadTile(bitmap);
        }
        var expectedArt = top.Select((color, i) => (uint)color >> 24 >= 128 ? color : ground[i]).ToArray();
        Check(w.OpenUpper[artTile.Y, artTile.X] == borrowedTile && !ground.SequenceEqual(expectedArt),
            $"the destination has a visible borrowed upper-layer tile (stored {w.OpenUpper[artTile.Y, artTile.X]:X}, opaque pixels {top.Count(c => (uint)c >> 24 >= 128)})");
        Pump(w.Open(source)); Pump(w.EnterMapEvents());
        var actor = new ScriptEvent { Id = w.BookModel.NewEventId(), Map = EventBook.FieldKey(big), Name = "Orchard sign", X = 12, Y = 9 };
        w.TestBook(book => book.Events.Add(actor));
        var doorId = ((ScriptRef)w.TestNewQuick("door", 11, 9)).Id;
        var edgeId = ((ScriptRef)w.TestNewQuick("door", 9, 37)).Id;
        Pump(w.Open(source)); Pump(w.EnterMapEvents());
        ScriptEvent Door(int id) => w.BookModel.Events.Single(e => e.Id == id);
        EventCommand Transfer(int id) => Door(id).Pages[0].Commands.Single(c => c.Op == "transfer");
        Check(Transfer(edgeId).N.Take(4).SequenceEqual([3, big, 9, 36]), "a quick door at the bottom edge starts with an in-bounds arrival off its touch tile");
        var lastRoomTile = new ScriptEvent { X = 11, Y = 30 };
        MainWindow.MakeQuick(lastRoomTile, "door", true, 0x104);
        Check(lastRoomTile.Pages[0].Commands.Last().Arg(3) == 29, "a default room door beside the bottom wall lands one tile away from its trigger");
        var special = new ScriptEvent { X = 9, Y = 16 };
        MainWindow.MakeQuick(special, "door", false, 0x80);
        Check(special.Pages[0].Commands.Last().Arg(1) == 0x2c, "a new door on a special screen starts with a destination supported by the exit system");
        string guide = w.GuideDocument();
        Check(guide.Contains("Edit destination…") && guide.Contains("Zoom to arrival") && guide.Contains("Facing on arrival"), "the Guide names the controls used to connect two maps");
        void Edit(EventCommand command, Action<EventWindow> work, bool accept = true)
        {
            w.TestCommandWindow = win => { win.Show(); Settle(); work(win); if (accept) win.TestOk(); else win.TestCancel(); };
            try { Pump(w.EditCommand(w, command, actor, activePage: actor.Pages[0])); }
            finally { w.TestCommandWindow = null; }
        }

        var smaller = new EventCommand("transfer", "legacy text", 3, big, 41, 30, 3, 1, 77);
        Edit(smaller, win =>
        {
            Select(win, "TransferDestination", small);
            Check(Shown(win) == new PixelPoint(19, 15) && Loaded(win).EventTile == Shown(win),
                "changing to a smaller map updates both coordinates and its marker to the last valid tile");
        });
        Check(smaller.N.SequenceEqual([3, small, 19, 15, 3, 1, 77]) && smaller.T == "legacy text",
            "selecting a smaller project map saves the same arrival tile shown in the window and keeps extra data");
        var stale = new EventCommand { Op = "transfer", N = [3, small, 41, 30], T = null };
        Edit(stale, win =>
        {
            Check(Shown(win) == new PixelPoint(41, 30) && Arrival(win).Contains("outside"), "already-saved out-of-bounds tiles are visible with a correction prompt");
            Named<TextBox>(win, "TransferSearch").Text = "Courtyard"; Settle(); Named<ListBox>(win, "TransferMatches").SelectedIndex = 0; Settle();
            Check(Shown(win) == new PixelPoint(41, 30), "reselecting the same saved map in search preserves a legacy arrival");
        });
        Check(stale.N.SequenceEqual([3, small, 41, 30]) && stale.T == null, "accepting a preexisting out-of-bounds arrival preserves its record");
        Edit(stale, win => { Pick(win, new(6, 7)); Check(Shown(win) == new PixelPoint(6, 7) && !Arrival(win).Contains("outside"), "an actual map click repairs a legacy out-of-bounds tile"); });
        var unavailable = new EventCommand { Op = "transfer", N = [3, 93518], T = null };
        Edit(unavailable, win => Check(Arrival(win).Contains("93518") && Arrival(win).Contains("OK keeps") && !win.GetVisualDescendants().OfType<EventMapPreview>().Any(),
            "a missing destination explains how to keep it and shows no substitute picture"));
        Check(unavailable.N.SequenceEqual([3, 93518]) && unavailable.T == null, "a missing map and its abbreviated arguments survive OK");
        var unknown = new EventCommand("transfer", "future", 99, 17, 3, 4, 5, 6, 7);
        Edit(unknown, win => Check(Named<ComboBox>(win, "TransferType").SelectedItem.ToString().Contains("99"), "an unknown saved destination type is identified"));
        Check(unknown.N.SequenceEqual([99, 17, 3, 4, 5, 6, 7]) && unknown.T == "future", "a future destination record survives an unchanged edit");

        var saved = new EventCommand("transfer", "", 3, big, 21, 13, 1, 0);
        Edit(saved, win =>
        {
            var dest = Named<ComboBox>(win, "TransferDestination");
            var search = Named<TextBox>(win, "TransferSearch");
            search.Text = "absent courtyard"; Settle();
            Check(!Named<ListBox>(win, "TransferMatches").IsVisible && dest.SelectedItem.ToString().Contains("Orchard"), "a search with no matches leaves the current destination selected");
            search.Text = "court"; Settle();
            var matches = Named<ListBox>(win, "TransferMatches");
            Check(matches.Items.Count == 1 && dest.SelectedItem.ToString().Contains("Orchard"), "typing a partial name filters destinations without changing the command");
            matches.SelectedIndex = 0; Settle();
            var map = Loaded(win);
            Check(map.Map.Size == new Size(320, 256) && Shown(win) == new PixelPoint(19, 13), "selecting a search result loads the real destination at its own dimensions");
            Check(!ground.SequenceEqual(expectedArt) && ReadTile((WriteableBitmap)map.Map).SequenceEqual(expectedArt),
                "the other map's upper-layer tile matches the source map pixel for pixel");
            Pick(win, new(7, 8));
            Select(win, "TransferFacing", 4); Select(win, "TransferTransition", 1);
            Check(map.ArrivalFacing == 4 && Shown(win) == new PixelPoint(7, 8) && Arrival(win).Contains("Courtyard"), "clicking a tile and changing facing updates the arrival readout and facing arrow");
            Snap(win, Path.Combine(folder, "transfer-destination.png"));
            Named<ToggleButton>(win, "TransferZoom").IsChecked = true; Settle(); Pick(win, new(8, 8));
            Check(!map.WholeMap && Shown(win) == new PixelPoint(8, 8) && map.TileAt(new(-1, -1)) == null, "zoom keeps clicks aligned with map tiles and rejects the margins");
            Named<NumericUpDown>(win, "TransferX").Value = 7; Settle();
            Check(map.EventTile == new PixelPoint(7, 8), "editing a tile coordinate moves the marker back to that exact tile");
        });
        Check(saved.N.SequenceEqual([3, small, 7, 8, 4, 1]), "a searched and clicked transfer keeps map, feet tile, facing and transition together");
        Edit(saved, win => { Select(win, "TransferDestination", big); Pick(win, new(31, 28)); }, false);
        Check(saved.N.SequenceEqual([3, small, 7, 8, 4, 1]), "Cancel discards changes to both the destination and its tile");
        Edit(saved, win =>
        {
            Select(win, "TransferDestination", big);
            var box = Named<ComboBox>(win, "TransferDestination");
            win.TestChoiceIds.TryGetValue(box, out var ids); box.SelectedIndex = Array.IndexOf(ids, small);
            Pump(Task.Delay(5));
            Select(win, "TransferDestination", big);
            Pump(Task.Delay(110));
            Check(Loaded(win).Map.Size == new Size(768, 608) && Arrival(win).Contains("Orchard"), "a late preview from an earlier selection cannot replace the current map");
        }, false);
        var edge = new EventCommand("transfer", "", 3, small, 7, 0);
        Edit(edge, win => Check(Shown(win).Y == 0 && Loaded(win).EventTile == new PixelPoint(7, 1) && Arrival(win).Contains("lands at 7, 1"),
            "a saved top-edge outdoor tile shows the actual feet position and preserves the requested row"));
        Check(edge.Arg(3) == 0, "simply viewing a top-row transfer keeps its saved coordinate");
        Edit(edge, win => { Pick(win, new(7, 0)); Check(Shown(win) == new PixelPoint(7, 1) && Named<NumericUpDown>(win, "TransferY").Minimum == 1
            && Arrival(win).Contains("nearest landing"), "clicking the outer edge shows the nearest outdoor landing and its actual numeric range"); });
        var wall = new EventCommand("transfer", "", 2, 0x104, 0, 31, 3, 1);
        Edit(wall, win =>
        {
            Check(Loaded(win).EventTile == new PixelPoint(1, 30) && Arrival(win).Contains("lands at 1, 30"), "legacy room-edge coordinates show where the game places Link inside the wall");
            Pick(win, new(31, 0));
            Check(Shown(win) == new PixelPoint(30, 2) && Arrival(win).Contains("nearest landing"), "choosing a room corner moves the marker to its playable entrance range");
        });

        var entrance = new EventCommand("transfer", null, 1, 0, 75, 44, 1, 1);
        Edit(entrance, win =>
        {
            var map = Loaded(win); var tile = map.EventTile;
            Pick(win, new(5, 10));
            Check(map.Map.Size == new Size(512, 512) && map.EventTile == tile && Arrival(win).Contains("set by the entrance")
                && !win.GetVisualDescendants().OfType<NumericUpDown>().Any(), "a game entrance shows its own room and a read-only arrival marker");
            Snap(win, Path.Combine(folder, "transfer-entrance.png"));
        });
        Check(entrance.N.SequenceEqual([1, 0, 75, 44, 1, 1]), "previewing an entrance preserves its original arguments");
        var own = new EventCommand("transfer", null, 2, room, 10, 12);
        Edit(own, win => Check(room >= MapCatalog.RoomCount && Loaded(win).Map.Size == new Size(512, 512) && Arrival(win).Contains("Gatehouse")
            && Named<ComboBox>(win, "TransferType").SelectedItem.ToString() == "Project room", "a project house opens by its own name, with its actual room and arrival tile"));
        int quadrant = Enumerable.Range(1, 63).First(q => Overworld.GameAreaHead(q) != q);
        var native = new EventCommand("transfer", null, 0, quadrant, 34, 44);
        Edit(native, win =>
        {
            Check(Loaded(win).Map.Size == new Size(1024, 1024) && Named<NumericUpDown>(win, "TransferX").Maximum == 63,
                "a saved quadrant uses its full native parent area for bounds and preview");
            var search = Named<TextBox>(win, "TransferSearch");
            search.Text = "0x" + quadrant.ToString("X2"); Settle();
            Check(Named<ListBox>(win, "TransferMatches").Items.Count == 1, "a native screen can be found by its hexadecimal ID"); search.Text = ""; Settle();
            Snap(win, Path.Combine(folder, "transfer-native.png"));
        });
        Check(native.N.SequenceEqual([0, quadrant, 34, 44]), "accepting a saved quadrant preserves the original screen ID");
        int little = Enumerable.Range(0, 64).First(i => !MapCatalog.IsLarge(i) && Overworld.GameAreaHead(i) == i);
        Edit(native, win => { Select(win, "TransferDestination", little); Check(Named<NumericUpDown>(win, "TransferX").Maximum == 31 && Shown(win) == new PixelPoint(31, 31), "small native areas offer exactly 32 by 32 tiles"); });
        var legacyArea = new EventCommand("transfer", null, 0, 0x80, 1, 2);
        Edit(legacyArea, win => Check(Arrival(win).Contains("unavailable"), "a special screen outside the game's exit range is identified as unavailable"));
        Check(legacyArea.Arg(1) == 0x80, "the original special screen is kept when accepted");

        w.TestPickCommand = () => "transfer";
        w.TestCommandWindow = win =>
        {
            win.Show(); Settle();
            Check(Named<ComboBox>(win, "TransferDestination").SelectedItem.ToString().Contains("Orchard") && Shown(win) == new PixelPoint(12, 11),
                "Add command starts a fresh transfer on this event's map near the event");
            win.TestOk();
        };
        w.TestEventWindow = win => { win.Show(); Settle(); Click(Named<Button>(win, "AddEventCommand")); Settle(); win.TestOk(); };
        void OpenEvent(int id) => Pump(w.EditEvent(w.OpenEvents.Single(e => e.Source is ScriptRef s && s.Id == id)));
        try { OpenEvent(actor.Id); }
        finally { w.TestPickCommand = null; w.TestCommandWindow = null; w.TestEventWindow = null; }
        Check(Transfer(actor.Id).N.Take(4).SequenceEqual([3, big, 12, 11]), "the ordinary command picker saves its source-aware default");

        w.TestCommandWindow = win =>
        {
            win.Show(); Settle(); Select(win, "TransferDestination", small); Pick(win, new(7, 8));
            Select(win, "TransferFacing", 4); Select(win, "TransferTransition", 1); win.TestOk();
        };
        w.TestEventWindow = win =>
        {
            win.Show(); Settle(); var edit = Named<Button>(win, "EditDoorDestination");
            Check(edit.IsEffectivelyVisible && Named<TextBlock>(win, "DoorDestination").Text.Contains("Orchard"), "opening a quick door exposes its current destination above the commands");
            Click(edit); Settle();
            Check(Named<TextBlock>(win, "DoorDestination").Text.Contains("Courtyard · tile 7, 8"), "the quick door immediately displays its edited destination");
            Press(win, "Undo"); Settle();
            Check(Named<TextBlock>(win, "DoorDestination").Text.Contains("Orchard"), "the command list's Undo restores the original destination on the door card");
            w.TestCommandListBox.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Avalonia.Input.Key.Y, KeyModifiers = KeyModifiers.Control }); Settle();
            Check(Named<TextBlock>(win, "DoorDestination").Text.Contains("Courtyard"), "Redo reapplies the destination to the door card and command");
            Snap(win, Path.Combine(folder, "transfer-quick-door.png")); win.TestOk();
        };
        try { OpenEvent(doorId); }
        finally { w.TestCommandWindow = null; w.TestEventWindow = null; }
        Check(Door(doorId).Pages[0].Commands.Select(c => c.Op).SequenceEqual(["sound", "transfer"]) && Transfer(doorId).N.SequenceEqual(saved.N),
            "the quick door shortcut edits only the transfer and keeps the door sound in order");
        w.TestBook(book =>
        {
            book.Events.Single(e => e.Id == edgeId).Pages[0].Commands.Add(unavailable);
        });
        w.TestEventWindow = win =>
        {
            win.Show(); Settle();
            Check(!Named<Button>(win, "EditDoorDestination").IsEffectivelyVisible, "a page with multiple transfers keeps each destination in its own command");
            win.TestCancel();
        };
        try { OpenEvent(edgeId); } finally { w.TestEventWindow = null; }

        Check(w.Save(), "the project saves with the clicked door destination");
        var book = EventBook.Beside(w.DataPath);
        var written = book.Events.Single(e => e.Id == doorId);
        Check(written.Pages[0].Commands.Last().N.SequenceEqual(saved.N) && book.Events.Single(e => e.Id == edgeId).Pages[0].Commands.Last().N.SequenceEqual([3, 93518]),
            "both the chosen tile and an unavailable target round-trip through the saved event book");
        var reopened = new MainWindow(new GameDataChoice("Transfer destinations", "", w.DataPath)) { Width = 1400, Height = 860 };
        try
        {
            reopened.Show(); Pump(reopened.Ready); Pump(reopened.Open(Find(reopened.Maps, MapKind.Field, big))); Pump(reopened.EnterMapEvents());
            var original = reopened.BookModel.Events.Single(e => e.Id == doorId);
            reopened.TestCommandWindow = win =>
            {
                win.Show(); Settle(); var map = Loaded(win);
                Check(map.Map.Size == new Size(320, 256) && map.EventTile == new PixelPoint(7, 8) && map.ArrivalFacing == 4 && Arrival(win).Contains("Courtyard"),
                    "a fresh editor reconstructs the saved destination, tile and facing on the actual map"); win.TestOk();
            };
            Pump(reopened.EditCommand(reopened, original.Pages[0].Commands.Last(), original));
        }
        finally { reopened.TestCommandWindow = null; reopened.Close(); }
        var play = GameEngine.Run(() => PlaySavedTransfer(w.DataPath, big, written));
        Pump(play);
        Check(play.Result.Map == EventBook.FieldKey(small) && play.Result.Tile == (7, 8) && play.Result.Facing == 6,
            $"walking through the saved door lands on the clicked tile facing right in the game ({play.Result})");
        Check(play.Result.Faded && play.Result.Finished, "the saved door fades out, restores the screen, and finishes its commands");
        Check(!play.Result.Warped, "the door between two maps is not heard as a magic warp");
        written.Pages[0].Sprite = (int)SpriteId.Whirlpool;
        var portal = GameEngine.Run(() => PlaySavedTransfer(w.DataPath, big, written));
        Pump(portal);
        Check(portal.Result.Map == EventBook.FieldKey(small) && portal.Result.Warped, $"a portal between two maps keeps the warp's sound ({portal.Result})");
        var toRoom = EventBook.Beside(w.DataPath).Events.Single(e => e.Id == doorId);
        toRoom.Pages[0].Commands[^1] = wall;
        var roomPlay = GameEngine.Run(() => PlaySavedTransfer(w.DataPath, big, toRoom));
        Pump(roomPlay);
        Check(roomPlay.Result.Map == EventBook.MapKey(true, 0x104) && roomPlay.Result.Tile == (30, 2) && roomPlay.Result.Facing == 4,
            $"the game lands on the previewed interior tile after clicking a room corner ({roomPlay.Result})");
        // the real game begun on a map of one's own, its story not begun: the first house is walked into, not slept in
        w.World.Start = new BookStart { Map = big, X = 9, Y = 9 };
        Check(w.Save(), "the project saves with Link's start on its own map");
        foreach (var (inside, there, bed) in new[] { (EntranceId.SickKidsHouse, RoomId.SickKidsHouse, false), (EntranceId.LinksHouse, RoomId.LinksHouse, true) })
        {
            var house = EventBook.Beside(w.DataPath).Events.Single(e => e.Id == doorId);
            house.Pages[0].Commands[^1] = new EventCommand("transfer", null, 1, (int)inside, 0, 0, 1, 1);
            var visit = GameEngine.Run(() => { var r = PlaySavedTransfer(w.DataPath, big, house, 0); return (r.Map, r.Tile, r.Asleep); });
            Pump(visit);
            Check(bed ? visit.Result.Asleep : !visit.Result.Asleep && visit.Result.Map == EventBook.MapKey(true, (int)there),
                bed ? $"the story still begins in Link's own bed ({visit.Result})" : $"before the story, Link walks into another house on his feet ({visit.Result})");
        }
        if (failures.Count != 0) throw new InvalidOperationException(string.Join(". ", failures));
        log($"Event transfers: {passed} passed");
    }

    private static (string Map, (int X, int Y) Tile, int Facing, bool Faded, bool Finished, bool Warped, bool Asleep) PlaySavedTransfer(string path, int source, ScriptEvent door, int story = 2)
    {
        bool warped = false;   // (the warp's sound was asked for)
        var snapshot = ZeldaRtl.CaptureState();
        var runner = MapEventRunner.Instance;
        void Frame(Buttons keys = Buttons.None)
        {
            ZeldaRtl.RunFrame((int)runner.Filter(keys, Buttons.None));
            runner.AfterFrame(); TextRegistry.Instance.AfterFrame();
            warped |= (Ram.sound_effect_1 & 0x3f) == ((int)SoundEffect.Poof & 0x3f);
        }
        try
        {
            runner.Use(new()); Ram.sram_progress_indicator = (byte)story;
            if (story == 0) Ram.sram_progress_flags = 0;
            WorldBook.Apply(path);
            var world = WorldBook.WorldOf(source);
            Game.World.ModWorlds.Warp(world, world.AddExit(0, door.X - 1, door.Y - 1), Facing.Right);
            for (int i = 0; i < 600 && !(Ram.main_module_index == 9 && Ram.submodule_index == 0 && i > 50); i++) Frame();
            Ram.link_player_handler_state = 0;
            runner.Use(new EventBook { Events = [door] });
            Frame(); Frame();
            string start = EventBook.FieldKey(source);
            bool faded = false;
            warped = false;   // (the way to the source map is not the door's)
            for (int i = 0; i < 1000; i++)
            {
                Frame(i < 70 && MapEventRunner.MapNow() == start ? Buttons.Right : Buttons.None);
                faded |= Game.Graphics.Grade.Fade < .05f;
                if (faded && MapEventRunner.MapNow() is { } map && map != start && !runner.Busy && Game.Graphics.Grade.Fade == 1f) break;
            }
            string finalMap = MapEventRunner.MapNow();
            return (finalMap, MapEventRunner.LinkCell(finalMap ?? start), Ram.link_direction_facing, faded, !runner.Busy && Game.Graphics.Grade.Fade == 1f, warped, Ram.link_player_handler_state == Triforge.ZeldaGame.Player.kPlayerState_AsleepInBed);
        }
        finally { runner.Use(new()); ZeldaRtl.RestoreState(snapshot); }
    }
}
