using Triforge.Api;
using System.Diagnostics;
using Avalonia;
using Avalonia.Input;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

/// <summary>
/// <c>--fix11</c> (the user's notes of 2026-12-06), on a copy of the game data, in Kakariko (18): the middle click takes
/// what is under (a sprite, the ground) and its drag still moves the view; the Test button's menu - Link's place chosen
/// by a click (a wall refused, Esc), the game from its start - and the game's arguments; going where a place leads
/// (Ctrl+click an entrance, back with Alt+Left, a room's way in leads to its area, the area beside by Ctrl+arrow and its
/// pill); a placed sprite's behaviour (the game's by default; "walks about" makes it an event figure, one step to
/// undo); a boss away from its room said so.
/// </summary>
internal static partial class SelfTest
{
    private static void Fix11(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"fix11 {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle() { for (int i = 0; i < 800 && (i < 6 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        var g = w.MapGrid;
        void Click(PixelPoint c, MouseButton b = MouseButton.Left, KeyModifiers k = KeyModifiers.None) { g.TestMove(c, k); g.TestButton(b, c, k); g.TestUp(c); Settle(); }

        // a game beside the editor (a file standing for it): the test's arguments caught
        string game = Path.Combine(folder, "game11");
        if (Directory.Exists(game)) Directory.Delete(game, true);
        Directory.CreateDirectory(game);
        File.WriteAllText(Path.Combine(game, OperatingSystem.IsWindows() ? "Triforge.exe" : "Triforge"), "");
        MainWindow.GameFolderOverride = game;
        ProcessStartInfo started = null;
        w.TestStart = psi => started = psi;
        string Args() => started == null ? "(not started)" : string.Join(" ", started.ArgumentList.Where(a => a.StartsWith("--TF_")));

        var kak = Find(w.Maps, MapKind.Area, 0x18);
        Pump(w.Open(kak)); Settle();
        w.ShowTab(SideTab.Place); w.SetZoom(2); Settle();

        // ---------------------------------------------------------------- the middle click: the pipette (the event layer's sprites)
        w.SetLayer(EditLayer.Events); Settle();
        var spr = w.OpenEvents.First(e => e.Source is OverworldSprite);
        int type = ((OverworldSprite)spr.Source).Type;
        Click(new PixelPoint(spr.X, spr.Y), MouseButton.Middle);
        Check("middle click on a sprite: it is the brush", w.Placing is { Kind: MainWindow.PlaceKind.Sprite } p && p.Value == type && w.Tool == PaintTool.Pencil, $"{spr.Title}: {w.Placing?.Name}");
        var ground = new PixelPoint(20, 50);
        Click(ground, MouseButton.Middle);
        Check("middle click on the ground: its tile is the brush (no sprite)", w.Placing == null && w.Tool == PaintTool.Pencil);
        var o0 = w.MapOffset;
        g.TestMove(ground); g.TestButton(MouseButton.Middle, ground); g.TestMove(new PixelPoint(22, 52)); g.TestUp(new PixelPoint(22, 52)); Settle();
        Check("middle drag: the view moves, nothing taken", w.MapOffset != o0 && w.Placing == null, $"{o0} -> {w.MapOffset}");
        w.SetTool(PaintTool.Select);

        // ---------------------------------------------------------------- Test play: the real game's project, no start of its own: the game's start
        started = null;
        Pump(w.TestPlay());
        for (int i = 0; i < 300 && started == null; i++) Pump(Task.Delay(20));
        Check("Test play (the real game's project): a new game from the game's start, no place, no kit", Args().Contains("--TF_TESTHERE=start") && !Args().Contains("TF_TESTKIT"), Args());
        w.StopTest();

        // ---------------------------------------------------------------- going where a place leads
        var door = w.OpenEvents.First(e => e.Kind == EventKind.Entrance && e.Leads);
        int room = door.To;
        Click(new PixelPoint(door.X, door.Y), MouseButton.Left, KeyModifiers.Control);
        Settle();
        Check("Ctrl+click an entrance: its room opens", w.OpenNode?.Kind == MapKind.Room && w.OpenNode.Id == room, $"{door.Title} -> {w.OpenNode?.Name}");
        var comeIn = w.OpenEvents.FirstOrDefault(e => e.Kind == EventKind.Start);
        Check("in the room, where Link comes in leads outside: Kakariko", comeIn != null && w.LeadsTo(comeIn)?.Id == 0x18, comeIn?.Title);
        Pump(w.TravelBack()); Settle();
        Check("Alt+Left: back to Kakariko", w.OpenNode?.Id == 0x18 && w.OpenNode.Kind == MapKind.Area);
        w.TestKey(Avalonia.Input.Key.Right, KeyModifiers.Control); Settle();
        Check("Ctrl+Right: the area beside opens", w.OpenNode?.Kind == MapKind.Area && w.OpenNode.Id != 0x18, w.OpenNode?.Name);
        w.TestKey(Avalonia.Input.Key.Left, KeyModifiers.Alt); Settle(); Settle();
        Check("Alt+Left again: Kakariko", w.OpenNode?.Id == 0x18);
        w.TestBesideView(false); w.SetEdgePills(true); Settle();   // (the names on the edges: a View choice, off at first)
        Check("the areas beside hidden: a pill on each side that has one", w.EdgeText(3) != null && w.EdgeText(0) != null, $"{w.EdgeText(0)} / {w.EdgeText(3)}");
        w.TestBesideView(true); Settle();

        // ---------------------------------------------------------------- a sprite's behaviour
        spr = w.OpenEvents.First(e => e.Source is OverworldSprite s && s.Type != 0xBD);
        var s0 = (OverworldSprite)spr.Source;
        var vit = w.OpenEvents.FirstOrDefault(e => e.Source is OverworldSprite v && v.Type == 0xBD) ?? spr;
        w.TestChooseCell(new PixelPoint(vit.X, vit.Y)); w.ShowTab(SideTab.Edit); Settle();
        Snap(w, Path.Combine(folder, "fix11_behaviour.png"));
        int j0 = w.JournalCount;
        Pump(w.TestMakeFigure(s0, EventMove.Random)); Settle();
        var fig = w.OpenEvents.FirstOrDefault(e => e.Kind == EventKind.Script && e.X == s0.X && e.Y == s0.Y);
        Check("Behaviour > Walks about: an event figure there, the sprite gone, one step", fig != null && !w.OpenEvents.Any(e => e.Source is OverworldSprite s && s == s0) && w.JournalCount == j0 + 1,
            fig?.Title + " " + fig?.Detail);
        Check("its page: the sprite, walks about, not the game's code", fig != null && w.TestScriptPage(fig) is { } pg && pg.Sprite == s0.Type && pg.Move == EventMove.Random && !pg.GameBehavior);
        w.TestKey(Avalonia.Input.Key.Z, KeyModifiers.Control); Settle();
        Check("Ctrl+Z: the sprite back", w.OpenEvents.Any(e => e.Source is OverworldSprite s && s == s0));
        Check("a boss away from its room is said so (Vitreous in Kakariko)", w.TestBossAway(0xBD) != null);
        Check("not an ordinary sprite", w.TestBossAway(s0.Type) == null);

        Log($"fix11: {ok} OK, {failed} FAILED");
    }
}
