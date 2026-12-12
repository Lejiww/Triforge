using Triforge.Api;
using PlaceKind = Triforge.Modding.PlaceKind;
using Avalonia;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

/// <summary>
/// <c>--ow4play</c> (phase 4's "done when"): a new area made with the editor's gestures, with the graphics of Link's
/// House: an area emptied (grass, no sprites, no secrets), a house (Link's House's tiles; its door led into a new
/// house), a cave (Refill Cave's cliff; its door led into a new cave), a pond with a whirlpool (led to Lake Hylia), the
/// flute's first place moved there, a pile of rocks hiding stairs as the game has them (the secret under it, its entrance led into another
/// new cave; the boots' dash breaks it); the new game file's flute, gloves, boots and flippers (the database's start); saved. ow4play_testhere.txt holds the
/// game data and where Link starts to play each one (the game run hidden: testhere.log names the rooms and areas).
/// </summary>
internal static partial class SelfTest
{
    private static void Ow4Play(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"ow4play {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle() { for (int i = 0; i < 800 && (i < 6 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        string P(string name) => Path.Combine(folder, "ow4play_" + name + ".png");
        void OpenArea(int id)
        {
            var node = Find(w.Maps, MapKind.Area, id);
            w.Select(node); Pump(w.Open(node)); Settle();
            w.FitMap(); Settle();
        }
        var t = w.TablesModel;
        var tiles = w.TilesModel;
        const int LinksHouse = 0x2c, RefillCave = 0x15;   // (Fairy Cave 1's cliff)
        OpenArea(LinksHouse);
        int look = w.OpenPicture.Look;
        var looks = w.AreaLooks;
        var lookAreas = Enumerable.Range(0, 0x80).Where(a => looks[a] == look && Find(w.Maps, MapKind.Area, a) != null).ToList();
        bool Ground(int tile) => tiles.Types(tile).All(x => TileTypes.Of(x).Name == "Ground");
        // the doorway around a game entrance
        PixelPoint DoorwayOf(OverworldDoor d)
        {
            var m = w.TestTiles(d.Area);
            for (int y = d.Y - 1; y <= d.Y + 1; y++)
                for (int x = d.X; x <= d.X + 1; x++)
                    if (y >= 0 && x >= 0 && y < m.GetLength(0) && x < m.GetLength(1) && w.TestIsDoorway(m[y, x])) return new PixelPoint(x, y);
            return new PixelPoint(d.X + 1, d.Y);
        }
        // a game's building: what is not ground around its doorway, inside a frame (its tiles, -1 for the ground)
        int[,] Grab(int area, PixelPoint dw, int left, int right, int up, bool flood, out PixelPoint door, out PixelPoint origin)
        {
            var m = w.TestTiles(area);
            int x0 = Math.Max(0, dw.X - left), x1 = Math.Min(m.GetLength(1) - 1, dw.X + right), y0 = Math.Max(0, dw.Y - up), y1 = Math.Min(m.GetLength(0) - 1, dw.Y + 1);   // (a door the game opens: the row below)
            var keep = new bool[m.GetLength(0), m.GetLength(1)];
            if (flood)
            {
                var q = new Queue<PixelPoint>(); q.Enqueue(dw); keep[dw.Y, dw.X] = true;
                while (q.Count > 0)
                {
                    var c = q.Dequeue();
                    foreach (var (nx, ny) in new[] { (c.X + 1, c.Y), (c.X - 1, c.Y), (c.X, c.Y + 1), (c.X, c.Y - 1) })
                        if (nx >= x0 && nx <= x1 && ny >= y0 && ny <= y1 && !keep[ny, nx] && !Ground(m[ny, nx])) { keep[ny, nx] = true; q.Enqueue(new PixelPoint(nx, ny)); }
                }
            }
            else for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) keep[y, x] = true;
            var cells = Enumerable.Range(y0, y1 - y0 + 1).SelectMany(y => Enumerable.Range(x0, x1 - x0 + 1).Where(x => keep[y, x]).Select(x => new PixelPoint(x, y))).ToList();
            int bx = cells.Min(c => c.X), by = cells.Min(c => c.Y), bw = cells.Max(c => c.X) - bx + 1, bh = cells.Max(c => c.Y) - by + 1;
            var s = new int[bh, bw];
            for (int y = 0; y < bh; y++) for (int x = 0; x < bw; x++) s[y, x] = keep[by + y, bx + x] ? m[by + y, bx + x] : -1;
            door = new PixelPoint(dw.X - bx, dw.Y - by);
            origin = new PixelPoint(bx, by);
            return s;
        }
        int A0 = -1;
        // where a stamp painted lies on the area's map
        PixelPoint Painted(int[,] st, PixelPoint near)
        {
            var m = w.TestTiles(A0);
            for (int r = 0; r < 6; r++)
                for (int y = near.Y - r; y <= near.Y + r; y++)
                    for (int x = near.X - r; x <= near.X + r; x++)
                    {
                        bool all = y >= 0 && x >= 0 && y + st.GetLength(0) <= m.GetLength(0) && x + st.GetLength(1) <= m.GetLength(1);
                        for (int yy = 0; all && yy < st.GetLength(0); yy++)
                            for (int xx = 0; all && xx < st.GetLength(1); xx++)
                                if (st[yy, xx] >= 0 && m[y + yy, x + xx] != st[yy, xx]) all = false;
                        if (all) return new PixelPoint(x, y);
                    }
            return near;
        }
        int MostUsed(IEnumerable<int> areas, Func<int, bool> good) =>
            areas.SelectMany(a => w.TestTiles(a).Cast<int>()).Where(good).GroupBy(x => x).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault(-1);

        // ---- the area: of Link's House's graphics, small, without doors nor whirlpool
        int A = lookAreas.Where(a => a < 0x40 && !MapCatalog.IsLarge(a) && a != LinksHouse && a != RefillCave
                && !w.EventsModel.Entrances.Any(d => d.Area == a) && !w.EventsModel.Holes.Any(d => d.Area == a)
                && !Enumerable.Range(0, t.Whirlpools.Count).Any(j => t.Whirlpools.Get("kWhirlpoolAreas", j) == a))
            .OrderBy(a => w.EventsModel.Sprites(a, 1).Count()).First();
        A0 = A;
        Log($"ow4play: the area {A:X2} {MapCatalog.AreaName(A)}");
        // the game's pieces taken first (the house, the cave, the water, a rock hiding stairs)
        var houseDoor = w.EventsModel.Entrances.First(d => d.Area == LinksHouse);
        var house = Grab(LinksHouse, DoorwayOf(houseDoor), 6, 6, 8, true, out var houseDw, out var houseOrg);
        var caveDoor = w.EventsModel.Entrances.First(d => d.Area == RefillCave);
        var cave = Grab(RefillCave, DoorwayOf(caveDoor), 3, 3, 4, false, out var caveDw, out var caveOrg);
        int water = MostUsed(lookAreas, x => tiles.Types(x).All(y => y == 0x08));
        // the grass: the most used ground of Link's House's area that is green (the area's own may be all woods)
        var pics = w.OpenPicture.TilePictures;
        bool Green(int tile)
        {
            if (!pics.TryGetValue(tile, out var px)) return false;
            double r = px.Average(c => c & 0xff), g = px.Average(c => c >> 8 & 0xff), b = px.Average(c => c >> 16 & 0xff);
            return g > r + 25 && g > b + 25;
        }
        int grass = MostUsed(new[] { LinksHouse }, x => Ground(x) && Green(x));
        var stairsWay = w.GameDoorWays().Where(x => x.Way == MainWindow.DoorWay.BySecret)
            .Select(x => (x.Door, S: w.EventsModel.Secrets(x.Door.Area).FirstOrDefault(s => (int)s.What == 0x84 && Math.Abs(s.X - x.Door.X - 1) <= 2 && Math.Abs(s.Y - x.Door.Y) <= 2)))
            .Where(x => x.S != null).OrderBy(x => looks[x.Door.Area] == look ? 0 : 1)
            .First();
        // the rocks over the stairs as the game has them (a pile of rocks the boots' dash breaks)
        int rock = w.TestTiles(stairsWay.Door.Area)[stairsWay.S.Y, stairsWay.S.X];
        int relX = stairsWay.S.X - stairsWay.Door.X, relY = stairsWay.S.Y - stairsWay.Door.Y;
        Log($"ow4play: house {house.GetLength(1)}x{house.GetLength(0)} door {houseDw.X},{houseDw.Y} (entrance {houseDoor.X - houseOrg.X},{houseDoor.Y - houseOrg.Y}); cave {cave.GetLength(1)}x{cave.GetLength(0)} door {caveDw.X},{caveDw.Y}; water {water:X} grass {grass:X}; stairs as in {stairsWay.Door.Area:X2} (rock {rock:X}, the secret at {relX},{relY} of the entrance)");
        Check("the game's pieces found: Link's House, Refill Cave's cliff, deep water, a rock hiding stairs", house.Length > 20 && cave.Length >= 12 && water >= 0 && grass >= 0 && rock >= 0);

        // ---- the area emptied: grass, no sprites, no secrets
        OpenArea(A);
        var full = new int[32, 32];
        for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) full[y, x] = grass;
        w.TestStampBrush(full);
        w.TestPaintAt(new PixelPoint(0, 0), PaintTool.Pencil); Settle();
        w.TestEmptyArea(); Settle();
        Check("emptied: grass everywhere, no sprites, no secrets", w.TestTiles(A).Cast<int>().All(x => x == grass)
            && Enumerable.Range(0, 3).All(st => !w.EventsModel.Sprites(A, st).Any()) && !w.EventsModel.Secrets(A).Any());

        // ---- the house: its tiles, its door into a new house
        var hAt = new PixelPoint(4, 4);
        w.TestStampBrush(house); w.TestPaintAt(hAt, PaintTool.Pencil); Settle();
        hAt = Painted(house, hAt);
        Pump(w.TestPlace(MainWindow.PlaceKind.Entrance, 0, new PixelPoint(hAt.X + houseDoor.X - houseOrg.X + 1, hAt.Y + houseDoor.Y - houseOrg.Y + 1))); Settle();   // (where the game has its own, from the building)
        var hDoor = w.EventsModel.Entrances.Last(d => d.Area == A);
        Check("the house drawn, its entrance on its doorway: Link goes in", w.TestWayIn(hDoor) == MainWindow.DoorWay.Doorway && w.LinkAsked, $"{hDoor.X},{hDoor.Y}");
        w.TestLinkNewHouse(); Settle();
        for (int i = 0; i < 300 && !w.LinkText.Contains("Click where Link arrives"); i++) Pump(Task.Delay(10));
        int houseRoom = w.LinkRoom;
        w.TestLinkNext(); Settle(); w.TestLinkDone(); Settle();
        hDoor = w.EventsModel.Entrances.First(d => d.Area == A && d.X == hDoor.X && d.Y == hDoor.Y);
        Check("its door led into a new house", t.Entrances.Get(EventTables.E + "rooms", hDoor.Entrance) == houseRoom && houseRoom >= MapCatalog.RoomCount, $"{houseRoom:X}");

        // ---- the cave: a cliff with its opening, its door into a new cave
        int NewCave(string name) => w.TestMakePlace(name, (int)PlaceKind.Cave, w.TestLooks((int)PlaceKind.Cave)[0].Room);
        OpenArea(A);
        var cAt = new PixelPoint(20, 3);
        w.TestStampBrush(cave); w.TestPaintAt(cAt, PaintTool.Pencil); Settle();
        cAt = Painted(cave, cAt);
        int caveRoom = NewCave("My cave"); Settle();
        OpenArea(A);
        Pump(w.TestPlace(MainWindow.PlaceKind.Entrance, 0, new PixelPoint(cAt.X + caveDoor.X - caveOrg.X + 1, cAt.Y + caveDoor.Y - caveOrg.Y + 1))); Settle();
        var cDoor = w.EventsModel.Entrances.Last(d => d.Area == A);
        Check("the cave drawn, its entrance on its opening: Link goes in", w.TestWayIn(cDoor) == MainWindow.DoorWay.Doorway && w.LinkAsked, $"{cDoor.X},{cDoor.Y}");
        Pump(w.TestLinkPick(caveRoom)); Settle();
        w.TestLinkNext(); Settle(); w.TestLinkDone(); Settle();
        cDoor = w.EventsModel.Entrances.First(d => d.Area == A && d.X == cDoor.X && d.Y == cDoor.Y);
        Check("its door led into a new cave", t.Entrances.Get(EventTables.E + "rooms", cDoor.Entrance) == caveRoom, $"{caveRoom:X}");

        // ---- the pond and its whirlpool, led to Lake Hylia
        OpenArea(A);
        var pond = new int[6, 8];
        for (int y = 0; y < 6; y++) for (int x = 0; x < 8; x++) pond[y, x] = water;
        var pAt = new PixelPoint(18, 18);
        w.TestStampBrush(pond); w.TestPaintAt(pAt, PaintTool.Pencil); Settle();
        pAt = Painted(pond, pAt);
        var whirl = new PixelPoint(pAt.X + 4, pAt.Y + 3);
        Pump(w.TestPutWhirlpool(whirl)); Settle();
        int j = w.TestWhirlpoolRow;
        w.TestWhirlpoolTo(0x35); Settle();
        Check("a pond, a whirlpool in it, led to Lake Hylia", j >= 0 && t.Birds.Get(EventTables.B + "ScreenIndex", 9 + j) == 0x35
            && w.EventsModel.Sprites(A, 1).Any(s => s.X == whirl.X && s.Y == whirl.Y), $"row {j}");

        // ---- the flute's first place
        var flute = new PixelPoint(14, 14);
        w.TestPutFlute(0, flute); Settle();
        Check("the flute's first place here", t.Birds.Get(EventTables.B + "ScreenIndex", 0) == A, $"{t.Birds.Get(EventTables.B + "ScreenIndex", 0):X}");

        // ---- rocks hiding stairs: the rocks, the secret under them, its entrance into another new cave
        int caveRoom2 = NewCave("My cave under the rock"); Settle();
        OpenArea(A);
        var rAt = new PixelPoint(6, 22);
        w.TestStampBrush(new[,] { { rock } }); w.TestPaintAt(rAt, PaintTool.Pencil); Settle();
        Log($"ow4play: painted at house {hAt}, cave {cAt}, pond {pAt}; rock there: {w.TestTiles(A)[rAt.Y, rAt.X] == rock}");
        Pump(w.TestPlace(MainWindow.PlaceKind.Secret, 0x84, rAt)); Settle();
        var sec = w.EventsModel.Secrets(A).FirstOrDefault(s => (int)s.What == 0x84);
        var rDoorAt = new PixelPoint(sec.X - relX, sec.Y - relY);
        Pump(w.TestPlace(MainWindow.PlaceKind.Entrance, 0, new PixelPoint(rDoorAt.X + 1, rDoorAt.Y + 1))); Settle();
        var rDoor = w.EventsModel.Entrances.Last(d => d.Area == A);
        Check("the rocks, the stairs under them (their secret), their entrance: Link goes in once they are broken",
            sec != null && w.TestWayIn(rDoor) == MainWindow.DoorWay.BySecret && w.TestTiles(A)[sec.Y, sec.X] == rock, $"secret {sec?.X},{sec?.Y} door {rDoor.X},{rDoor.Y}");
        Pump(w.TestLinkPick(caveRoom2)); Settle();
        w.TestLinkNext(); Settle(); w.TestLinkDone(); Settle();
        rDoor = w.EventsModel.Entrances.First(d => d.Area == A && d.X == rDoor.X && d.Y == rDoor.Y);
        Check("the stairs led into a new cave", t.Entrances.Get(EventTables.E + "rooms", rDoor.Entrance) == caveRoom2, $"{caveRoom2:X}");
        OpenArea(A);
        Snap(w, P("area"));

        // ---- the new file's flute (the bird's), gloves, boots (their dash) and flippers (their swim); saved
        var start = w.SpritesModel.Start;
        start.Items = new SortedDictionary<string, int> { ["Flute"] = 3 };
        start.Equipment = new SortedDictionary<string, int> { ["Gloves"] = 1, ["Boots"] = 1, ["Flippers"] = 1 };
        bool saved = w.Save();
        var db = GameDatabase.Read(Path.Combine(folder, "roms", "TEST", "zelda3_assets.dat"));
        Check("saved, the new file's flute, gloves, boots and flippers in the database", saved && db.Start?.Items?["Flute"] == 3 && db.Start.Equipment?["Flippers"] == 1);
        string data = Path.Combine(folder, "roms", "TEST");
        string at(PixelPoint c) => $"a:{A:X}:{c.X}:{c.Y}:1";
        // each one: where Link starts (Test here's a:AREA:X:Y), the buttons held (TF_HOLD, from the warp at frame
        // ~418: up to the door, a step right on the doorway's edge, back out down) and what testhere.log says
        File.WriteAllText(Path.Combine(folder, "ow4play_testhere.txt"), string.Join("\n", new[]
        {
            "data=" + data,
            "house=" + at(new PixelPoint(hDoor.X, hDoor.Y + 3)) + " | 460-560:16;561-566:128;567-700:16;800-900:32 | " + $"into room {houseRoom:X}, out in area {A:X}",
            "cave=" + at(new PixelPoint(cDoor.X, cDoor.Y + 2)) + " | 460-465:128;466-620:16;700-1000:32 | " + $"into room {caveRoom:X}, out in area {A:X}",
            "rocks=" + at(new PixelPoint(sec.X, sec.Y + 2)) + " | 460-466:16;480-560:256;600-760:16 | " + $"into room {caveRoom2:X}",
            "whirlpool=" + at(new PixelPoint(whirl.X, whirl.Y + 4)) + " | 460-560:16 | in area 35",
            "flute=a:18:20:20:1 | 460-464:2;1040-1044:1 | " + $"in area {A:X} (its tile {flute.X},{flute.Y})",
        }) + "\n");
        Log($"ow4play: {ok} OK, {failed} FAILED of {n}");
    }
}
