using Avalonia;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--dungeon3d</c> (phase 3's "done when"): a small dungeon made from nothing with the editor's own gestures - a new
/// dungeon, its rooms on the floor plan, a floor above, stairs, a pit, a chest with a small key, a key door, a boss -,
/// no "advanced" window opened, saved; then the Test here of its entrance written (dungeon3d_testhere.txt: the game's
/// arguments) for the game to play it. Checked (OK / FAILED), pictures.
///   1F:  D (7,6) under the pit            2F:  C (7,6) chest (small key), pit -> D
///        E (7,7) entrance, stairs up -> L      L (7,7) stairs down -> E
///        K (8,7) key door down to B
///        B (8,8) the boss
/// The way: E, stairs up, L, up to C, the chest, the pit, D, down to E, right to K, the key door, B.
/// Played by the game hidden with the arguments written and kPlay (--TF_HOLD: frames and buttons, B=1 ... A=256 X=512):
/// testhere.log then names each room Link goes into, with his floor and keys (E 1F, L 2F, C, D 1F with 1 key, E, K,
/// B with 0: the key door opened); the dungeon's map (X) shows each floor's rooms in place.
/// </summary>
internal static partial class SelfTest
{
    private const string kPlay = "760-767:64;772-800:16;860-960:16;960-1140:144;1141-1400:16;1405-1410:256;1415-1420:256;"
        + "1520-1625:64;1626-1720:16;1870-1975:128;1976-2369:32;2370-2600:128;2601-2771:128;2772-3300:32";

    private static void Dungeon3D(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"dungeon3d {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle() { for (int i = 0; i < 800 && (i < 6 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        void Ready() { for (int i = 0; i < 600 && (w.RoomItems.Count == 0 || w.RoomBusy); i++) Pump(Task.Delay(10)); Settle(); }
        string P(string name) => Path.Combine(folder, "dungeon3d_" + name + ".png");
        var ro = w.RoomModel;
        var plan = w.PlanControl;
        void OpenRoom(int id)
        {
            var node = Find(w.Maps, MapKind.Room, id);
            w.Select(node); Pump(w.Open(node)); Ready();
            w.SetTool(PaintTool.Select); w.FitMap(); Settle();
        }
        void Pictures() { for (int i = 0; i < 1500 && plan.Rooms.Any(r => r.Picture == null); i++) Pump(Task.Delay(10)); }

        // the boss's room of the game this one is made like (Eastern Palace's Armos Knights)
        const int GameBoss = 0xc8;
        var bossSprites = w.RoomEventsModel.Sprites(GameBoss).ToList();
        int bossGfx = w.PropsModel.Header(GameBoss)[3];
        Log($"dungeon3d: the game's boss room {GameBoss:X}: sprites {string.Join(" ", bossSprites.Select(s => $"{s.Type:X2}@{s.X},{s.Y}"))}, sprites' graphics {bossGfx}");

        // a new dungeon, its first floor
        var looks = w.TestLooks(0);
        int E = w.TestMakePlace("Test Keep", 0, looks.First(l => l.Name.Contains("Eastern")).Room);
        Ready();
        int place = w.PlaceIdOf(E);
        Check("a new dungeon, its entrance open", E >= 0x200 && w.OpenId == E, $"{E:X3}");
        w.TestTogglePlan(); Settle();
        int K = w.TestMakeRoom(8, 7, 0);
        int B = w.TestMakeRoom(8, 8, 0);
        int D = w.TestMakeRoom(7, 6, 0);
        Pictures();
        Check("1F: four rooms on the plan, doors between those that touch", plan.Rooms.Count == 4 && plan.Rooms.Sum(r => r.Doors.Count) == 6, $"{plan.Rooms.Count} rooms, {plan.Rooms.Sum(r => r.Doors.Count)} doors");
        int f2 = w.TestAddFloor(place, true);
        int L = ro.Extras.First(r => (r >> 8) != (E >> 8));
        int C = w.TestMakeRoom(7, 6, 0);
        Pictures();
        Check("2F: two rooms", f2 == 1 && plan.Rooms.Count == 2 && (L & 0xff) == (E & 0xff), $"L {L:X3}, C {C:X3}");
        Snap(w, P("plan_2f"));
        w.TestTogglePlan(); Settle();
        w.TestRenameRoom(K, "Key hall"); w.TestRenameRoom(B, "Boss room"); w.TestRenameRoom(D, "Under the pit");
        w.TestRenameRoom(L, "Landing"); w.TestRenameRoom(C, "Chest room");

        // E: stairs up; L: stairs down at the same place
        OpenRoom(E);
        w.TestPut(w.RoomPieces.First(p => p.Family == 2 && p.Id == 0x2d), new PixelPoint(12, 28), 0); Ready();
        int upSlot = w.TestStairs.FirstOrDefault().Slot;
        OpenRoom(L);
        w.TestPut(w.RoomPieces.First(p => p.Family == 2 && p.Id == 0x2e), new PixelPoint(12, 28), 0); Ready();
        OpenRoom(E);
        // (the assistant, in pictures: the place's rooms, where Link arrives, the way back)
        var st = w.TestStairs.First();
        w.TestWay(E, upSlot, st.X, st.Y); Settle();
        Check("the stairs' assistant: the place's rooms in pictures", w.LinkAsked && w.LinkText.Contains("Stairs: where they lead"), w.LinkText);
        Pump(w.TestLinkPick(L)); Settle();
        for (int i = 0; i < 300 && !w.LinkText.Contains("The way back"); i++) Pump(Task.Delay(10));
        Snap(w, P("stairs_assistant"));
        w.TestLinkDone(); Settle(); Pump(Task.Delay(300)); Settle();
        Check("the stairs: up from the entrance to the landing, and back", upSlot > 0 && w.TestWayOf(E, upSlot) == L && w.TestWayOf(L, 1) == E, $"slot {upSlot}");
        // C: a chest with a small key, a pit falling to D
        OpenRoom(C);
        Pump(w.TestPlace(MainWindow.PlaceKind.Chest, 0, new PixelPoint(30, 36))); Settle();
        w.TestSetChest(0, (int)ReceiptId.SmallKey); Settle();
        w.TestPut(w.RoomPieces.First(p => p.Family == 1 && p.Id == 0xa4), new PixelPoint(10, 28), 0); Ready();
        w.TestWay(C, 0, -1, -1); Settle();
        Pump(w.TestLinkPick(D)); Settle();
        for (int i = 0; i < 300 && !w.LinkText.Contains("lands at the same place"); i++) Pump(Task.Delay(10));
        w.TestLinkDone(); Settle(); Pump(Task.Delay(300)); Settle();
        Check("the chest holds a small key", w.RoomEventsModel.ChestsOf(C).Count == 1 && w.RoomEventsModel.ChestsOf(C)[0].Item == (int)ReceiptId.SmallKey);
        Check("the pit: the room falls to the one under it", w.TestPits && w.TestWayOf(C, 0) == D);
        Snap(w, P("chest_room"));
        // K: its door down to B a key door
        OpenRoom(K);
        var door = w.RoomItems.FirstOrDefault(i => i.Kind == RoomItemKind.Door && i.Y > 256);
        if (door != null) { var (side, pos) = (1, w.RoomModel.Get(K).Doors.SelectMany(d => d).First(d => ((int)d.Side & 3) == 1).Position); w.TestDoor(door, side, pos, (byte)RoomDoorType.SmallKey); Ready(); }
        bool KeyDoors() => ro.Get(K).Doors.SelectMany(d => d).Any(d => ((int)d.Side & 3) == 1 && d.Type == (byte)RoomDoorType.SmallKey)
            && ro.Get(B).Doors.SelectMany(d => d).Any(d => ((int)d.Side & 3) == 0 && d.Type == (byte)RoomDoorType.SmallKey);
        Check("the key hall's door down: a small key's, its face in the boss room too (the game counts it open otherwise)", KeyDoors());
        string label = w.UndoLabel(true);
        w.UndoStep(true); Ready();
        bool undone = !ro.Get(B).Doors.SelectMany(d => d).Any(d => d.Type == (byte)RoomDoorType.SmallKey) && !ro.Get(K).Doors.SelectMany(d => d).Any(d => d.Type == (byte)RoomDoorType.SmallKey);
        w.UndoStep(false); Ready();
        Check("one step to undo for both faces, named", undone && KeyDoors() && label?.Contains("its face") == true, label);
        Snap(w, P("key_hall"));
        // B: the boss (the game's Armos Knights, their sprites' graphics), the dungeon's boss room
        OpenRoom(B);
        w.ShowTab(SideTab.Map); Settle();
        w.TestSetRoomHeader(3, bossGfx); Settle();
        foreach (var s in bossSprites.Where(s => !s.IsKeyDrop && !s.IsOverlord))
            Pump(w.TestPlace(MainWindow.PlaceKind.Sprite, s.Type, new PixelPoint(s.X * 2, s.Y * 2)));
        Settle();
        w.TestSetBoss(place, B);
        Check("the boss in its room, the dungeon's boss room", w.RoomEventsModel.Sprites(B).Count == bossSprites.Count(s => !s.IsKeyDrop && !s.IsOverlord) && w.BossOf(place) == B, $"{w.RoomEventsModel.Sprites(B).Count} sprites");
        Snap(w, P("boss_room"));

        // saved, the test of its entrance written for the game
        bool saved = w.Save();
        Check("saved", saved && File.Exists(Path.Combine(folder, "roms", "TEST", Triforge.Modding.RoomBook.FileName)));
        OpenRoom(E);
        w.LastHover = new PixelPoint(7 * 2 + 1, 17 * 2 + 1);
        string at = w.PrepareTest(Path.Combine(folder, "testhere"));
        File.WriteAllText(Path.Combine(folder, "dungeon3d_testhere.txt"),
            string.Join("\n", w.TestArgs) + "\n--TF_HOLD=" + kPlay + "\n" + string.Join("\n", new[] { ("E", E), ("K", K), ("B", B), ("D", D), ("L", L), ("C", C) }.Select(p => $"{p.Item1}={p.Item2:X}")) + "\n");
        Check("Test here at the entrance", at.StartsWith($"r:{E:X}:"), at);
        Log($"dungeon3d: {ok} OK, {failed} FAILED of {n}");
    }
}
