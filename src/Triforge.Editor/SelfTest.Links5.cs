using Triforge.Api;
using Avalonia;
using Avalonia.Media;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--links5</c> (phase 5's "done when": a new house linked to an area, there and back, without typing a number):
/// in Kakariko, Sick Boy's House's door given a new house with the assistant (① + New house or cave, ② its door out
/// glowing, Link in front of it, ③ the way back) - its own entrance (the view, the floor), the house's door out made;
/// undone and redone as one step; a door put with the Entrance brush asks where it leads and Cancel takes it back; a
/// hole led into the house; a game start moved; the links view (K) green. Saved; the Test here written
/// (links5_testhere.txt: the game's arguments and kPlay5) for the game to walk in by the door and back out.
/// </summary>
internal static partial class SelfTest
{
    // in front of Sick Boy's House: up into the door, the house, down out of it again
    private const string kPlay5 = "760-900:16;1150-1260:32";

    private static void Links5(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"links5 {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle() { for (int i = 0; i < 800 && (i < 6 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        string P(string name) => Path.Combine(folder, "links5_" + name + ".png");
        var t = w.TablesModel;
        const string E = EventTables.E;
        const int Kakariko = 0x18;
        void OpenArea(int id)
        {
            var node = Find(w.Maps, MapKind.Area, id);
            w.Select(node); Pump(w.Open(node)); Settle();
            w.FitMap(); Settle();
        }
        OpenArea(Kakariko);
        var ev = w.OpenEvents.First(e => e.Kind == EventKind.Entrance && e.Title.StartsWith("Sick Boy"));
        var door = (OverworldDoor)ev.Source;
        int entrances = t.Entrances.Count, oldEntrance = door.Entrance;
        int sickBoy = t.Entrances.Get(E + "rooms", oldEntrance);
        Log($"links5: Sick Boy's door {door.X},{door.Y} entrance {oldEntrance} -> room {sickBoy:X}; {entrances} entrances");

        // ① the assistant, a new house
        w.TestLinkStart(door, false); Settle();
        Check("the assistant asks where the door leads", w.LinkAsked, w.LinkText);
        Snap(w, P("1_where"));
        w.TestLinkNewHouse(); Settle();
        for (int i = 0; i < 300 && !w.LinkText.Contains("Click where Link arrives"); i++) Pump(Task.Delay(10));
        int house = w.LinkRoom;
        Check("a new house made, past the game's rooms", house >= MapCatalog.RoomCount && w.RoomModel.Has(house), $"{house:X}");
        var (ax, ay) = w.LinkArrival;
        Check("② Link put in front of the door the house will have (the bottom wall's middle)", ax is > 200 and < 312 && ay > 440, $"{ax},{ay}; {w.LinkText}");
        Snap(w, P("2_arrive"));
        w.TestLinkNext(); Settle();
        Check("③ the way back said made", w.LinkText.Contains("The way back") && w.LinkText.Contains("door out is made"), w.LinkText);
        Snap(w, P("3_back"));
        int steps = w.JournalAt;
        w.TestLinkDone(); Settle();
        var now = w.EventsModel.Entrances.First(d => d.Area == Kakariko && d.X == door.X && d.Y == door.Y);
        int e = now.Entrance;
        Check("the door has its own entrance, into the house", e == entrances && t.Entrances.Count == entrances + 1 && t.Entrances.Get(E + "rooms", e) == house, $"entrance {e} -> {t.Entrances.Get(E + "rooms", e):X}");
        int px = t.Entrances.Get(E + "playerX", e), py = t.Entrances.Get(E + "playerY", e);
        Check("Link's place in the house: the click's", px == (house & 15) * 512 + ax - 8 && py == (house >> 4) * 512 + ay - 20, $"{px:X},{py:X}");
        Check("the house's view and floor (no typing)", t.Entrances.Get(E + "scrollY", e) >> 9 == (house >> 4) && t.Entrances.Get(E + "floor", e) == 0,
            $"scroll {t.Entrances.Get(E + "scrollX", e):X},{t.Entrances.Get(E + "scrollY", e):X} floor {t.Entrances.Get(E + "floor", e)}");
        var outs = w.RoomModel.Get(house).Doors.SelectMany(d => d).Where(d => d.Type == 0x12).ToList();
        Check("the house's door out made in its bottom wall", outs.Count == 1 && ((int)outs[0].Side & 3) == 1, $"{outs.Count}");
        Check("Sick Boy's other doors untouched (the game's entrance kept)", t.Entrances.Get(E + "rooms", oldEntrance) == sickBoy);
        Check("one step to undo", w.JournalAt == steps + 1, w.UndoLabel(true) ?? "");
        Settle();
        var states = w.TestLinkStates();
        w.TestLinksView(true); Settle();
        Check("the links view: the door green, into the house", states.Any(s => s.Words == MapCatalog.Title(house) && s.Color == Color.Parse("#7fd18b")) && w.LinkCards > 5,
            $"{w.LinkCards} cards; {string.Join("; ", states.Take(6).Select(s => s.Words))}");
        Snap(w, P("4_links"));
        w.TestLinksView(false); Settle();

        // undone, redone: one step
        Pump(w.UndoStep(true)); Settle();
        var back = w.EventsModel.Entrances.First(d => d.Area == Kakariko && d.X == door.X && d.Y == door.Y);
        Check("undone: the door, the entrances, the house as before", back.Entrance == oldEntrance && t.Entrances.Count == entrances && !w.RoomModel.Has(house), $"{back.Entrance} {t.Entrances.Count}");
        Pump(w.UndoStep(false)); Settle();
        var again = w.EventsModel.Entrances.First(d => d.Area == Kakariko && d.X == door.X && d.Y == door.Y);
        Check("redone", again.Entrance == e && w.RoomModel.Has(house) && w.RoomModel.Get(house).Doors.SelectMany(d => d).Count(d => d.Type == 0x12) == 1);

        // a door put with the brush: where it leads asked at once; Cancel takes it back, no step
        int before = w.EventsModel.Entrances.Count(), at = w.JournalAt;
        Pump(w.TestPlace(MainWindow.PlaceKind.Entrance, 0, new PixelPoint(30, 30))); Settle();
        Check("a door put: the assistant at once", w.LinkAsked && w.EventsModel.Entrances.Count() == before + 1);
        w.TestLinkCancel(); Settle();
        Check("Cancel: the door gone, no step", !w.LinkAsked && w.EventsModel.Entrances.Count() == before && w.JournalAt == at);

        // a hole into the house: no way back asked
        Pump(w.TestPlace(MainWindow.PlaceKind.Hole, 0, new PixelPoint(30, 30))); Settle();
        var hole = w.EventsModel.Holes.Last(d => d.Area == Kakariko);
        Pump(w.TestLinkPick(house)); Settle();
        w.TestLinkArrive(256, 300, false); Settle();
        Check("a hole: no way back", w.LinkText.Contains("A hole has no way back"), w.LinkText);
        w.TestLinkDone(); Settle();
        var holeNow = w.EventsModel.Holes.First(d => d.Area == Kakariko && d.X == hole.X && d.Y == hole.Y);
        Check("the hole leads into the house, Link lands where clicked", t.Entrances.Get(E + "rooms", holeNow.Entrance) == house
            && t.Entrances.Get(E + "playerY", holeNow.Entrance) == (house >> 4) * 512 + 280 && t.Entrances.Get(E + "doorwayOrientation", holeNow.Entrance) == 0);
        Pump(w.UndoStep(true)); Settle();
        Check("the hole undone (the door kept)", !w.EventsModel.Holes.Any(d => d.Area == Kakariko && d.X == hole.X && d.Y == hole.Y)
            && w.EventsModel.Entrances.Any(d => d.Entrance == e));

        // a game start moved with the same gesture
        var start = t.Starts.Row(0);
        w.TestGameStart(0); Settle();
        Pump(w.TestLinkPick(house)); Settle();
        w.TestLinkArrive(256, 300, false); Settle();
        Check("a game start in the house", t.Starts.Get(EventTables.S + "rooms", 0) == house && !w.LinkAsked);
        Pump(w.UndoStep(true)); Settle();
        Check("the game start undone", t.Starts.Row(0).SequenceEqual(start));

        // saved; the game walks in by the door and out again
        bool saved = w.Save();
        Check("saved", saved);
        OpenArea(Kakariko);
        w.LastHover = new PixelPoint(door.X + 1, door.Y + 3);
        string where = w.PrepareTest(Path.Combine(folder, "testhere"));
        File.WriteAllText(Path.Combine(folder, "links5_testhere.txt"),
            string.Join("\n", w.TestArgs) + "\n--TF_HOLD=" + kPlay5 + $"\nhouse={house:X}\nentrance={e}\n");
        Check("Test here in front of the door", where.StartsWith("a:18:"), where);
        Log($"links5: {ok} OK, {failed} FAILED of {n}");
    }
}
