using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// The event windows' test (<c>--eventwin</c>, on a copy of the game data): each kind's window opened off screen
/// (its tabs' pictures evwin_*.png), changed through its own controls (lists, numbers, buttons), OK or Cancel; then
/// undone, saved and read back; and how many of the game's entrances the view made from Link's place gives exactly.
/// </summary>
internal static partial class SelfTest
{
    private static void EventWindows(MainWindow w, string folder, Action<string> Log)
    {
        void Settle() { for (int i = 0; i < 30; i++) Pump(Task.Delay(20)); }
        var t = w.Tables;
        {
            var check = new EventTables(new GameDataFile(w.DataPath));
            check.UseLayouts(r => w.RoomModel.Get(r).LayoutByte >> 2);
            var (same, all) = check.CheckViews();
            Log($"event windows: the view made from Link's place = the game's own for {same} of its {all} entrances");
        }

        // a window shown off screen, each tab's picture, then the test's own changes
        void Run(MapEvent ev, string tag, Action<EventWindow> act)
        {
            w.TestEventWindow = win =>
            {
                win.Show();
                for (int i = 0; i < win.TabCount; i++) { win.ShowTab(i); Snap(win, Path.Combine(folder, $"evwin_{tag}_{i}.png")); }
                win.ShowTab(0);
                Dispatcher.UIThread.RunJobs();
                act(win);
                Dispatcher.UIThread.RunJobs();
            };
            Pump(w.EditEvent(ev));
            Settle();
            w.TestEventWindow = null;
            if (w.OpenSessions != "") Log($"journal: LEFT OPEN after {tag}: {w.OpenSessions}");
        }

        var area = FindNode(w, MapKind.Area, 0x2c);
        w.Select(area); Pump(w.Open(area)); w.SetEventMode(true); Settle();
        // an entrance: a new entrance of its own, Link's place moved 16 pixels right in the new one's room
        var door = w.OpenEvents.First(e => e.Source is OverworldDoor && e.Kind == EventKind.Entrance);
        int count = t.Entrances.Count, before = ((OverworldDoor)door.Source).Entrance;
        int oldX = t.Entrances.Get(EventTables.E + "playerX", before);
        Run(door, "entrance", win =>
        {
            Press(win, "New entrance (a copy of this one)");
            win.ShowTab(1);   // Arrival
            Dispatcher.UIThread.RunJobs();
            var x = Row<NumericUpDown>(win, "Link's place, x");
            x.Value += 16;
            Dispatcher.UIThread.RunJobs();
            Log("event windows: entrance OK: " + (win.TestOk() ?? "closed"));
        });
        var d2 = w.OpenEvents.First(e => e.Source is OverworldDoor o && o.X == ((OverworldDoor)door.Source).X && o.Y == ((OverworldDoor)door.Source).Y);
        int made = ((OverworldDoor)d2.Source).Entrance;
        Log($"event windows: entrances {count} -> {t.Entrances.Count}; the door takes {before} -> {made}; Link x {oldX:X} -> {t.Entrances.Get(EventTables.E + "playerX", made):X}; the old one kept: {t.Entrances.Get(EventTables.E + "playerX", before) == oldX}");
        // undone: the door takes its entrance again
        w.Undo(); Settle();
        Log($"event windows: undo: the door takes {((OverworldDoor)w.OpenEvents.First(e => e.Source is OverworldDoor o && o.X == ((OverworldDoor)door.Source).X && o.Y == ((OverworldDoor)door.Source).Y).Source).Entrance}");
        w.Redo(); Settle();

        // a way out: Link 2 tiles right; Cancel first (nothing changes), then OK
        var exit = w.OpenEvents.First(e => e.Source is ExitRef);
        int row = ((ExitRef)exit.Source).Index, ex = t.Exits.Get(EventTables.X + "XCoord", row);
        Run(exit, "exit", win => { Row<NumericUpDown>(win, "Link's place, x").Value += 2; Dispatcher.UIThread.RunJobs(); win.Close(); });
        Log($"event windows: way out cancelled: x {(t.Exits.Get(EventTables.X + "XCoord", row) == ex ? "the same" : "CHANGED")}");
        Run(w.OpenEvents.First(e => e.Source is ExitRef), "exit", win => { Row<NumericUpDown>(win, "Link's place, x").Value += 2; Dispatcher.UIThread.RunJobs(); win.TestOk(); });
        Log($"event windows: way out OK: x {ex:X} -> {t.Exits.Get(EventTables.X + "XCoord", row):X}, scroll {t.Exits.Get(EventTables.X + "ScrollX", row):X}");
        // a sprite: its type, and only in the story's last step
        var sprite = w.OpenEvents.First(e => e.Source is OverworldSprite);
        Run(sprite, "owsprite", win =>
        {
            Row<ComboBox>(win, "Type").SelectedIndex = 3;
            Dispatcher.UIThread.RunJobs();
            Log("event windows: a sprite in no step: " + (Checks(win).All(c => { c.IsChecked = false; return true; }) ? win.TestOk() ?? "accepted" : "?"));
            Checks(win).Last().IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Log("event windows: sprite OK: " + (win.TestOk() ?? "closed"));
        });
        Log($"event windows: sprites by step now: {string.Join(", ", Enumerable.Range(0, 3).Select(s => w.EventsModel.Sprites(0x2c, s).Count))}");
        // a new way out from the right button's menu, made with its window (OK)
        w.TestEventWindow = win => { win.Show(); Dispatcher.UIThread.RunJobs(); win.TestOk(); };
        Pump(w.TestNewEvent(() =>
        {
            int r = t.Exits.Add(0);
            t.PlaceExit(r, MainWindow.TestExitScreen(0x2c, 10, 10), 10, 10, false);
            t.Exits.Set("kExitDataRooms", r, 0x104);
            return new ExitRef(r);
        }));
        w.TestEventWindow = null;
        Log($"event windows: a new way out: {t.Exits.Count} ways out; shown: {w.OpenEvents.Count(e => e.Source is ExitRef)}");

        // a room: Link comes in, the game's start, a sprite's key, a chest made big
        var room = FindNode(w, MapKind.Room, 0x104);
        w.Select(room); Pump(w.Open(room)); w.SetEventMode(true); Settle();
        Run(w.OpenEvents.First(e => e.Source is EntranceRef), "comein", win => win.TestOk());
        Run(w.OpenEvents.First(e => e.Source is StartRef), "gamestart", win => win.TestOk());
        Run(w.OpenEvents.First(e => e.Source is RmSprite), "roomsprite", win =>
        {
            Row<ComboBox>(win, "Drops when defeated").SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();
            win.TestOk();
        });
        Log($"event windows: the room's sprites: {string.Join(", ", w.RoomEventsModel.Sprites(0x104).Select(s => s.IsKeyDrop ? "key" : Engine.Events.SpriteName(s.Type)))}");
        Run(w.OpenEvents.First(e => e.Source is RmChest), "chest", win =>
        {
            Checks(win).First().IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            win.TestOk();
        });
        Settle();
        Log($"event windows: the chest now: {w.OpenEvents.First(e => e.Kind == EventKind.Chest).Title}; big chest objects: {w.RoomModel.Get(0x104).Objects.Sum(l => l.Count(RoomObjectBytes.IsBigChest))}");
        Run(w.OpenEvents.First(e => e.Source is DoorRef), "door", win => win.TestOk());
        Run(w.OpenEvents.First(e => e.Source is RmSecret), "pot", win => win.TestOk());

        // saved and read back
        var expectE = t.Entrances.Row(made);
        var expectX = t.Exits.Row(row);
        int exits = t.Exits.Count;
        bool saved = w.Save();
        var back = new EventTables(new GameDataFile(w.DataPath));
        Log($"event windows: saved {saved}; read back: entrances {back.Entrances.Count}, the new one {(back.Entrances.Row(made).SequenceEqual(expectE) ? "the same" : "DIFFERENT")}; ways out {back.Exits.Count}/{exits}, the moved one {(back.Exits.Row(row).SequenceEqual(expectX) ? "the same" : "DIFFERENT")}");
    }

    private static MapNode FindNode(MainWindow w, MapKind kind, int id) => Find(w.Maps, kind, id);

    private static IEnumerable<CheckBox> Checks(Window win) => win.GetVisualDescendants().OfType<CheckBox>().Where(c => c.IsEffectivelyVisible);

    // the control of a setting, by its name (the shown tab's)
    private static T Row<T>(Window win, string label) where T : Control
    {
        var l = win.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == label);
        return ((Grid)l.Parent).Children.OfType<T>().First();
    }

    private static void Press(Window win, string text)
    {
        Dispatcher.UIThread.RunJobs();
        win.UpdateLayout();
        var b = win.GetVisualDescendants().OfType<Button>().First(x => x.Content as string == text);
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }
}
