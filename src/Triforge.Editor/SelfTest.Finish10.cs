using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--finish10</c> (the plan's phase 10, the finish): the guided tour (six bubbles, each inside the window beside what
/// it tells of, Escape ends it, kept seen), the keys (F1), plain words in the lists (no "Colours 29", no "Overlord 05"),
/// the window and its dialogs at 1024 x 768 (nothing past their edges), times of opening a map and a card.
/// </summary>
internal static partial class SelfTest
{
    private static void Finish10(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"finish10 {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle(int k = 12) { for (int i = 0; i < k; i++) Pump(Task.Delay(25)); }

        // (the editor's settings in the test's own game folder: the player's never touched)
        string game = Path.Combine(folder, "game10");
        Directory.CreateDirectory(game);
        MainWindow.GameFolderOverride = game;

        // ---------------------------------------------------------------- 1024 x 768
        w.Width = 1024; w.Height = 768;
        Pump(w.GoToMap(MapKind.Area, 0x2c)); Settle(30);
        Snap(w, Path.Combine(folder, "finish10_1024_area.png"));
        Check("the window at 1024 x 768: nothing past its right edge (the top bar's buttons, the column)", Overflow(w) is var o1 && o1.Count == 0, string.Join("; ", Overflow(w).Take(6)));

        // ---------------------------------------------------------------- the guided tour
        w.StartTour(); Settle(10);
        var places = new List<string>();
        bool inside = true;
        for (int i = 0; i < 6; i++)
        {
            Snap(w, Path.Combine(folder, $"finish10_tour{i + 1}.png"));
            var b = w.TestTourBubble();
            places.Add($"{i + 1}: {b.X:0},{b.Y:0} {b.Width:0}x{b.Height:0}");
            inside &= b.X >= 0 && b.Y >= 0 && b.Right <= w.Bounds.Width && b.Bottom <= w.Bounds.Height;
            if (i < 5) { w.NextTourStep(); Settle(6); }
        }
        Check("the tour: six bubbles, each inside the window", inside && w.TourStep == 5, string.Join("; ", places));
        w.EndTour(); Settle();
        Check("Escape / Skip ends it, kept seen", !w.TourShown && w.TestTourSeen, "");

        // ---------------------------------------------------------------- F1
        w.ShowKeys(); Settle(20);
        var keys = w.KeysWindow;
        Snap(keys, Path.Combine(folder, "finish10_keys.png"));
        Check("F1: the keys, by group", keys != null && keys.IsVisible, "");
        keys?.Close(); Settle();

        // ---------------------------------------------------------------- plain words
        Pump(w.GoToMap(MapKind.Room, 0x12)); Settle(20);
        w.TestShowTab(2); Settle(20);
        Snap(w, Path.Combine(folder, "finish10_room_map.png"));
        var words = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(w.InspectorPanel).OfType<ComboBox>().SelectMany(c => c.Items.OfType<string>()).ToList();   // (the Map panel: in the Inspector)
        var technical = words.Where(t => System.Text.RegularExpressions.Regex.IsMatch(t, @"^(Colours|Graphics|Floor|Overlord) \d+|\(layout \d|0x[0-9A-F]")).Take(5).ToList();
        Check("the room's Map tab: its lists in plain words", words.Count > 20 && technical.Count == 0, $"{words.Count} words; {string.Join(" | ", technical)}; e.g. {string.Join(" | ", words.Take(4))}");

        // ---------------------------------------------------------------- times
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Pump(w.GoToMap(MapKind.Area, 0x18)); Settle(1);
        long area = sw.ElapsedMilliseconds;
        sw.Restart();
        Pump(w.GoToMap(MapKind.Room, 0xc9)); Settle(1);
        long room = sw.ElapsedMilliseconds;
        Check("a map opens in under a second (an area, a room)", area < 1000 && room < 1000, $"area {area} ms, room {room} ms");
        Snap(w, Path.Combine(folder, "finish10_1024_room.png"));
        // a room's piece chosen: its card as every card of the column (picture, name, ✕)
        w.ShowTab(SideTab.Place); w.SetTool(PaintTool.Select); w.FitMap(); Settle();
        var wall = w.RoomItems.FirstOrDefault(i => i.Kind == RoomItemKind.Object && i.Name.Contains("wall"));
        long card = -1;
        if (wall != null)
        {
            var c = new PixelPoint(wall.X / 8, (wall.Y + wall.H / 2) / 8);
            sw.Restart();
            w.MapGrid.TestMove(c, Avalonia.Input.KeyModifiers.None); w.MapGrid.TestButton(Avalonia.Input.MouseButton.Left, c, Avalonia.Input.KeyModifiers.None); w.MapGrid.TestUp(c);
            for (int i = 0; i < 200 && w.ChosenRoomItem == null; i++) Pump(Task.Delay(5));
            Pump(Task.Delay(1));
            card = sw.ElapsedMilliseconds;
            Settle(20);
        }
        Snap(w, Path.Combine(folder, "finish10_piece_card.png"));
        Check("a room's piece chosen: its card in the column's style", wall != null && w.ChosenRoomItem != null && Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(w.EditPanel).OfType<Border>().Any(b => b.Classes.Contains("card") && b.IsVisible), wall?.Name ?? "no wall");
        sw.Restart();
        w.PrepareTest(Path.Combine(folder, "testhere"));
        long test = sw.ElapsedMilliseconds;
        Check("a card shows in under a quarter of a second, a test is made ready in under 5 seconds", card is >= 0 and < 250 && test < 5000, $"card {card} ms, test {test} ms");
        Check("a room at 1024 x 768: nothing past the window's edges", Overflow(w).Count == 0, string.Join("; ", Overflow(w).Take(6)));

        MainWindow.GameFolderOverride = null;
        // ---------------------------------------------------------------- rooms: their names, their small pictures
        var dungeonRooms = w.Maps[0].Children.First(c => c.Name == "Dungeons").Children.SelectMany(d => d.Children).SelectMany(f => f.Children).Where(r => r.Kind == MapKind.Room).ToList();
        var plain = dungeonRooms.Where(r => System.Text.RegularExpressions.Regex.IsMatch(r.Name, @"^(North|South|Middle|West|East|North-west|North-east|South-west|South-east) room( \d+)?$")).ToList();
        File.WriteAllLines(Path.Combine(folder, "finish10_room_names.txt"), dungeonRooms.Select(r => $"{r.Id:X3} {MapCatalog.Title(r.Id)}"));
        Check("the dungeons' rooms named by what they are about (their puzzle, their enemies), few by their place alone", plain.Count * 4 < dungeonRooms.Count,
            $"{plain.Count} of {dungeonRooms.Count} by place alone; e.g. {string.Join(" | ", dungeonRooms.Where(r => r.Name.Contains('(')).Take(6).Select(r => r.Name))}");
        Log($"finish10: {ok} OK, {failed} FAILED of {n}");
    }

    // the controls shown whose box goes past their window's right or bottom edge (not inside a scroller)
    private static List<string> Overflow(Window win)
    {
        var l = new List<string>();
        foreach (var c in win.GetVisualDescendants().OfType<Control>())
        {
            if (!c.IsEffectivelyVisible || c.Bounds.Width < 1 || c is ScrollContentPresenter || c.FindAncestorOfType<ScrollViewer>() != null) continue;
            if (c is not (Button or TextBlock or ComboBox or TextBox)) continue;
            var p = c.TranslatePoint(new Avalonia.Point(0, 0), win);
            if (p is not { } at) continue;
            // (clipped by a parent: not seen past the edge)
            if (at.X + c.Bounds.Width > win.Bounds.Width + 1 || at.Y + c.Bounds.Height > win.Bounds.Height + 1)
                if (!Clipped(c, win)) l.Add($"{c.GetType().Name} '{(c as TextBlock)?.Text ?? (c as Button)?.Content?.ToString()}' at {at.X:0},{at.Y:0} {c.Bounds.Width:0}x{c.Bounds.Height:0}");
        }
        return l;
    }

    private static bool Clipped(Control c, Window win)
    {
        for (var p = c.GetVisualParent(); p != null && p != win; p = p.GetVisualParent())
            if (p is Control pc && pc.ClipToBounds && pc.TranslatePoint(new Avalonia.Point(0, 0), win) is { } at && at.X + pc.Bounds.Width <= win.Bounds.Width + 1 && at.Y + pc.Bounds.Height <= win.Bounds.Height + 1) return true;
        return false;
    }
}
