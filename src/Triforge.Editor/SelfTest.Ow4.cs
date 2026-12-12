using Triforge.Api;
using Avalonia;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

/// <summary>
/// <c>--ow4</c> (the plan's phase 4, the whole overworld), checked (OK / FAILED) part by part:
/// 4.A a large area's size: its events with commands and the transfers onto it follow their tile, its ways out keep
/// Link's place, one step to undo and redo; 4.B the areas beside; 4.C after an area's event; 4.D the bird's places,
/// whirlpools, gravestones, the mirror; 4.E the tiles' types, new tiles, animated tiles.
/// </summary>
internal static partial class SelfTest
{
    private static void Ow4(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"ow4 {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle() { for (int i = 0; i < 800 && (i < 6 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        string P(string name) => Path.Combine(folder, "ow4_" + name + ".png");
        static bool SameTiles(int[,] a, int[,] b) => a.GetLength(0) == b.GetLength(0) && a.GetLength(1) == b.GetLength(1) && a.Cast<int>().SequenceEqual(b.Cast<int>());
        void OpenArea(int id)
        {
            var node = Find(w.Maps, MapKind.Area, id);
            w.Select(node); Pump(w.Open(node)); Settle();
            w.FitMap(); Settle();
        }
        var t = w.TablesModel;
        var book = w.BookModel;

        // ---- 4.A: Kakariko (large) made four areas and large again
        const int Kak = 0x18;
        OpenArea(Kak);
        w.TestNewScript(40, 40); Settle();
        var ev = book.Events.Last();
        w.TestNewScript(4, 4); Settle();
        var caller = book.Events.Last();
        w.TestBook(b => caller.Pages[0].Commands.Add(new EventCommand { Op = "transfer", N = new[] { 0, Kak, 40, 41 } }));
        var exitRows = Enumerable.Range(0, t.Exits.Count).Where(r => (t.Exits.Get(EventTables.X + "ScreenIndex", r) & 0x3f) is 0x18 or 0x19 or 0x20 or 0x21 && t.Exits.Get(EventTables.X + "ScreenIndex", r) < 0x40).ToList();
        var exitsBefore = exitRows.Select(r => (t.Exits.Get(EventTables.X + "XCoord", r), t.Exits.Get(EventTables.X + "YCoord", r))).ToList();
        var rowsBefore = Enumerable.Range(0, t.Exits.Count).ToDictionary(r => r, r => t.Exits.Row(r));
        int steps = w.JournalAt;
        Pump(w.ResizeArea(Kak, false)); Settle();
        var tr = caller.Pages[0].Commands.Last();
        Check("made small: the event with commands on its screen", ev.Map == EventBook.MapKey(false, 0x21) && ev.X == 8 && ev.Y == 8, $"{ev.Map} {ev.X},{ev.Y}");
        Check("the transfer onto it follows its tile", tr.N[1] == 0x21 && tr.N[2] == 8 && tr.N[3] == 9, string.Join(",", tr.N));
        Check("an event on the top left screen stays", caller.Map == EventBook.MapKey(false, Kak) && caller.X == 4);
        var rowsSmall = Enumerable.Range(0, t.Exits.Count).ToDictionary(r => r, r => t.Exits.Row(r));
        var exitsSmall = exitRows.Select(r => (t.Exits.Get(EventTables.X + "XCoord", r), t.Exits.Get(EventTables.X + "YCoord", r))).ToList();
        Check("its ways out keep Link's place", exitsSmall.SequenceEqual(exitsBefore) && exitRows.Count > 0, $"{exitRows.Count} ways out");
        // (a way out onto the bottom right screen: its loading place counted from that screen now, 32 rows and 32 columns less)
        var br = exitRows.Where(r => t.Exits.Get(EventTables.X + "ScreenIndex", r) == 0x21).ToList();
        Check("a way out onto a quarter: its loading place from its own screen", br.All(r => t.Exits.Get(EventTables.X + "Map16LoadSrcOff", r) == rowsBefore[r][2] - 32 * 0x80 - 32 * 2),
            string.Join(" ", br.Select(r => $"{rowsBefore[r][2]:X}->{t.Exits.Get(EventTables.X + "Map16LoadSrcOff", r):X}")));
        Check("one step", w.JournalAt == steps + 1, w.UndoLabel(true) ?? "");
        Pump(w.UndoStep(true)); Settle();
        Check("undone: the event back on Kakariko", w.BookModel.Events.Any(e => e.Id == ev.Id && e.Map == EventBook.MapKey(false, Kak) && e.X == 40),
            string.Join(" ", w.BookModel.Events.Where(e => e.Id == ev.Id).Select(e => $"{e.Map} {e.X},{e.Y}")));
        var bookNow = w.BookModel;
        var trNow = bookNow.Events.First(e => e.Id == caller.Id).Pages[0].Commands.Last();
        Check("undone: the transfer back on Kakariko", trNow.N[1] == Kak && trNow.N[2] == 40 && t.Layout.Get("kOverworldMapIsSmall", 0x19) == 0, string.Join(",", trNow.N));
        Pump(w.UndoStep(false)); Settle();
        bookNow = w.BookModel;
        Check("redone", bookNow.Events.First(e => e.Id == ev.Id).Map == EventBook.MapKey(false, 0x21) && t.Layout.Get("kOverworldMapIsSmall", 0x19) == 1);
        Pump(w.ResizeArea(Kak, true)); Settle();
        bookNow = w.BookModel;
        var evBack = bookNow.Events.First(e => e.Id == ev.Id);
        Check("large again: the event back at its tile", evBack.Map == EventBook.MapKey(false, Kak) && evBack.X == 40 && evBack.Y == 40, $"{evBack.Map} {evBack.X},{evBack.Y}");
        // (a view across two quarters was moved into its own when the area was small: the others come back as they were)
        var inside = rowsBefore.Keys.Where(r => !rowsSmall[r].Skip(3).Take(2).SequenceEqual(rowsBefore[r].Skip(3).Take(2)) == false).ToList();
        Check("large again: every way out whose view fitted its screen as the game had it", inside.All(r => t.Exits.Row(r).SequenceEqual(rowsBefore[r])), $"{inside.Count} of {rowsBefore.Count}");
        OpenArea(Kak);
        w.TestPropertiesWindow = win => { win.Show(); Pump(Task.Delay(1500)); Snap(win, P("size")); win.Close(); };
        Pump(w.EditProperties()); Settle();
        // ---- 4.B: the areas beside
        OpenArea(Kak);
        w.TestBesideView(true); Settle();   // (View > Areas beside: not shown until asked)
        for (int i = 0; i < 600 && w.BesideStrips < 6; i++) Pump(Task.Delay(10));
        var strips = w.BesideList;
        Check("the areas beside: six strips, drawn by the game", w.BesideStrips == 6 && new[] { 0x10, 0x11, 0x1a, 0x22, 0x28, 0x29 }.All(a => strips.Any(st => st.Area == a)),
            string.Join(" ", strips.Select(st => $"{st.Area:X2}@{st.At.X},{st.At.Y}")));
        Snap(w, P("beside"));
        w.SetTool(PaintTool.Pencil); w.ChooseObject(0); Settle();
        int brush = w.Brush[0, 0];
        var before10 = (int[,])w.TestTiles(0x10).Clone();
        int at = w.JournalAt;
        w.TestBesidePaint(0x10, 100, -10); Settle();
        var after10 = w.TestTiles(0x10);
        Check("the pencil on a strip paints that area (its bottom edge)", after10[31, 6] == brush && before10[31, 6] != brush && w.JournalAt == at + 1, $"{before10[31, 6]:X} -> {after10[31, 6]:X} (brush {brush:X}); {w.UndoLabel(true)}");
        for (int i = 0; i < 600 && w.BesideStrips < 6; i++) Pump(Task.Delay(10));
        Snap(w, P("beside_painted"));
        Pump(w.UndoStep(true)); Settle();
        Check("undone: that area as it was, Kakariko still open", w.TestTiles(0x10)[31, 6] == before10[31, 6] && w.OpenId == Kak);
        w.TestBesideView(false); Settle();
        Check("hidden (N)", w.BesideStrips == 0);
        w.TestBesideView(true); Settle();
        for (int i = 0; i < 600 && w.BesideStrips < 6; i++) Pump(Task.Delay(10));
        w.TestBesideClick(0x1a); Settle();
        Check("a click on a strip goes there", w.OpenId == 0x1a);

        // ---- 4.C: after an area's event (the Lumberjacks' tree, 0x02: the game opens its hole once Agahnim is beaten)
        const int Lj = 0x02;
        OpenArea(Lj);
        var own = (int[,])w.TestTiles(Lj).Clone();
        Pump(w.TestAfterView(true)); Settle();
        var game = w.AfterOverlay(Lj);
        Check("after its event: the game's tiles shown, marked", w.AfterOn && game.Length == 18 && game.All(c => w.AfterTileAt(c[0], c[1]) == c[2]) && w.AfterMarked > 0,
            $"{game.Length} tiles, {w.AfterMarked} marked; (12,17) {own[17, 12]:X} -> {w.AfterTileAt(12, 17):X}");
        Snap(w, P("after"));
        w.SetTool(PaintTool.Pencil); w.ChooseObject(0); Settle();
        // (the brush's first tile, its place; how many tiles it puts that differ from the area's)
        var bru = w.Brush;
        var bcells = Enumerable.Range(0, bru.Length).Select(i => (X: 4 + i % bru.GetLength(1), Y: 4 + i / bru.GetLength(1), V: bru[i / bru.GetLength(1), i % bru.GetLength(1)])).Where(c => c.V >= 0).ToList();
        int bx = bcells[0].X, by = bcells[0].Y, b0 = bcells[0].V, added = bcells.Count(c => c.V != own[c.Y, c.X]);
        at = w.JournalAt;
        w.TestPaintAt(new PixelPoint(4, 4), PaintTool.Pencil); Settle();
        var mine = w.AfterOverlay(Lj);
        Check("painted after the event: into the database, the area's own tiles untouched, one step",
            w.TestTiles(Lj)[by, bx] == own[by, bx] && w.AfterTileAt(bx, by) == b0 && mine.Any(c => c[0] == bx && c[1] == by && c[2] == b0) && mine.Length == game.Length + added
            && w.SpritesModel.World.EventOverlays?.ContainsKey("0x02") == true && w.JournalAt == at + 1, $"{mine.Length} tiles; {w.UndoLabel(true)}");
        w.TestPaintAt(new PixelPoint(12, 17), PaintTool.Eraser); Settle();
        Check("the eraser puts back the area's own tile", w.AfterTileAt(12, 17) == own[17, 12] && !w.AfterOverlay(Lj).Any(c => c[0] == 12 && c[1] == 17));
        Pump(w.UndoStep(true)); Settle();
        Pump(w.UndoStep(true)); Settle();
        Check("undone twice: the game's own again (nothing in the database)", w.SpritesModel.World.EventOverlays == null && w.AfterTileAt(bx, by) == own[by, bx] && w.AfterTileAt(12, 17) == game.First(c => c[0] == 12 && c[1] == 17)[2]);
        Pump(w.UndoStep(false)); Settle();
        Pump(w.TestAfterView(false)); Settle();
        Check("the view off: the area's own tiles", !w.AfterOn && w.TileAt(bx, by) == own[by, bx] && w.AfterMarked == 0);
        // the game reads them: the database written, then the game's own function draws them
        string data = Path.Combine(folder, "after_data");
        Directory.CreateDirectory(data);
        string assets = Path.Combine(data, "zelda3_assets.dat");
        w.SpritesModel.WriteTo(assets, copy: true);
        var db = GameDatabase.Read(assets);
        var cells = db.World?.EventOverlays?["0x02"];
        var drawn = Pump2(GameEngine.Run(() =>
        {
            var keep = Triforge.ZeldaGame.Overworld.EventOverlays;
            var ram = new byte[0x2000];
            Array.Copy(Triforge.ZeldaGame.Ram.g_ram, 0x2000, ram, 0, ram.Length);
            ushort si = Triforge.ZeldaGame.Ram.overworld_screen_index;
            try
            {
                Triforge.ZeldaGame.Overworld.EventOverlays = new() { [Lj] = cells };
                Triforge.ZeldaGame.Ram.overworld_screen_index = Lj;
                Triforge.ZeldaGame.Overworld.Overworld_LoadEventOverlay();
                return (int)Triforge.ZeldaGame.Ram.Get_dung_bg2(by * 64 + bx);
            }
            finally
            {
                Array.Copy(ram, 0, Triforge.ZeldaGame.Ram.g_ram, 0x2000, ram.Length);
                Triforge.ZeldaGame.Ram.overworld_screen_index = si;
                Triforge.ZeldaGame.Overworld.EventOverlays = keep;
            }
        }));
        Check("written in the database (world.eventOverlays), drawn so by the game", cells != null && cells.Length == game.Length + added && drawn == b0, $"{cells?.Length} tiles, ({bx},{by}) = {drawn:X}");
        // ---- 4.D: the bird's places, the whirlpools, the gravestones, the mirror
        int[] gamePos = { 0xa16, 0x99e, 0x9a2, 0x9aa, 0x92e, 0x934, 0x88a, 0x88e, 0x796, 0x79e, 0x7a4, 0x7aa, 0x690, 0x5b2, 0x508 };
        var gameGraves = Triforge.ZeldaGame.Ancilla.GameGravestones();
        Check("the game's 15 gravestones, their places in the graveyard's map as the game has them", gameGraves.Length == 15
            && gameGraves.Select(g => Triforge.ZeldaGame.Ancilla.GravePos(g[0], g[1], 0x14)).SequenceEqual(gamePos) && gameGraves.Count(g => g[2] == 1) == 1 && gameGraves.Count(g => g[2] == 2) == 1);
        OpenArea(0x14);
        var marks = w.EventsShown.Where(e => e.Kind == EventKind.Grave).ToList();
        Check("the graveyard: its 15 gravestones marked", marks.Count == 15, $"{marks.Count}");
        Snap(w, P("graves"));
        var g0 = marks.First(e => ((GraveRef)e.Source).Index == 0);
        at = w.JournalAt;
        w.Move(g0, new PixelPoint(g0.X + 2, g0.Y)); Settle();
        Check("a gravestone dragged: its place in the database, one step", w.TestGraves[0][0] == gameGraves[0][0] + 32 && w.SpritesModel.World.Graves != null && w.JournalAt == at + 1,
            $"{gameGraves[0][0]:X} -> {w.TestGraves[0][0]:X}");
        w.TestSetGraveKind(3, 2); Settle();
        Check("its kind changed (stairs under it)", w.TestGraves[3][2] == 2);
        Pump(w.UndoStep(true)); Settle(); Pump(w.UndoStep(true)); Settle();
        Check("undone: the game's gravestones (nothing in the database)", w.SpritesModel.World.Graves == null && w.TestGraves[0][0] == gameGraves[0][0]);
        OpenArea(Kak);
        var kakBefore = (int[,])w.TestTiles(Kak).Clone();
        at = w.JournalAt;
        Pump(w.TestPutGrave(new PixelPoint(21, 21))); Settle();
        var gnew = w.TestGraves.Last();
        Check("a gravestone put on Kakariko: the stone's tiles and its place, one step", w.TestGraves.Length == 16 && gnew[0] == 0 * 512 + 20 * 16 && gnew[1] == 3 * 512 + 20 * 16
            && w.TestTiles(Kak)[20, 20] != kakBefore[20, 20] && w.EventsShown.Any(e => e.Kind == EventKind.Grave) && w.JournalAt == at + 1, $"{gnew[0]},{gnew[1]}; {w.UndoLabel(true)}");
        Pump(w.UndoStep(true)); Settle();
        Check("undone: no stone, the tiles back", w.TestGraves.Length == 15 && w.TestTiles(Kak)[20, 20] == kakBefore[20, 20]);
        // the flute's first place (Death Mountain)
        var tb = w.TablesModel.Birds;
        OpenArea(0x03);
        var flute = w.EventsShown.FirstOrDefault(e => e.Source is BirdRef { Row: 0 });
        Check("the flute's first place marked on its area", flute != null && flute.Title == "Flute spot 1", flute?.Title ?? "none");
        int fx = tb.Get(EventTables.B + "LinkXCoord", 0);
        w.Move(flute, new PixelPoint(flute.X + 3, flute.Y)); Settle();
        Check("dragged: the bird puts Link there, the flute's map marks it there", tb.Get(EventTables.B + "LinkXCoord", 0) != fx && w.TestFluteIcons[0][0] == tb.Get(EventTables.B + "LinkXCoord", 0)
            && w.SpritesModel.World.FluteIcons != null, $"{fx} -> {tb.Get(EventTables.B + "LinkXCoord", 0)}");
        Snap(w, P("flute"));
        Pump(w.UndoStep(true)); Settle();
        Check("undone: the game's place and mark", tb.Get(EventTables.B + "LinkXCoord", 0) == fx && w.SpritesModel.World.FluteIcons == null);
        // a whirlpool's end (Lake Hylia's: kWhirlpoolAreas[0] = 0x35, bird row 9)
        int wTo = tb.Get(EventTables.B + "ScreenIndex", 9);
        OpenArea(wTo);
        var end = w.EventsShown.FirstOrDefault(e => e.Source is BirdRef { Row: 9 });
        Check("a whirlpool's end marked where it comes out", end != null && end.To == 0x35, $"{wTo:X2}: {end?.Title}");
        w.TestWhirlpoolTo(0, Kak); Settle();
        OpenArea(Kak);
        Check("led to Kakariko: its end there", tb.Get(EventTables.B + "ScreenIndex", 9) == Kak && w.EventsShown.Any(e => e.Source is BirdRef { Row: 9 }));
        Pump(w.UndoStep(true)); Settle();
        int whirls = w.TablesModel.Whirlpools.Count, rows = tb.Count;
        OpenArea(Kak);   // (the undo went back to where that change was made)
        Pump(w.TestPutWhirlpool(new PixelPoint(30, 40))); Settle();
        Check("a whirlpool put on Kakariko: its sprite, a whirlpool and a bird row more", w.TablesModel.Whirlpools.Count == whirls + 1 && tb.Count == rows + 1
            && w.TablesModel.Whirlpools.Get("kWhirlpoolAreas", whirls) == Kak && w.EventsModel.Sprites(Kak, w.SpriteStep).Any(sp => sp.Type == 0xBA && sp.X == 30) && w.EventsShown.Any(e => e.Source is BirdRef br && br.Row == 9 + whirls),
            $"{whirls} -> {w.TablesModel.Whirlpools.Count}, rows {rows} -> {tb.Count}");
        Pump(w.UndoStep(true)); Settle();
        Check("undone", w.TablesModel.Whirlpools.Count == whirls && tb.Count == rows && !w.EventsModel.Sprites(Kak, w.SpriteStep).Any(sp => sp.Type == 0xBA));
        // the mirror, from the Dark World's Kakariko (the Village of Outcasts)
        OpenArea(0x58);
        Pump(w.TestMirrorView(true)); Settle();
        int bonks = w.MirrorBonkCount;
        Check("the mirror: the Light World's places that send Link back, by the game's own test", bonks > 100 && bonks < w.MirrorCells - 100, $"{bonks} of {w.MirrorCells}");
        Snap(w, P("mirror"));
        at = w.JournalAt;
        w.TestMirrorBlock(new PixelPoint(10, 12)); Settle();
        Check("a place marked where it cannot put Link: in the database, one step", w.TestMirrorBlocks.Length == 1 && w.TestMirrorBlocks[0][0] == 10 && w.TestMirrorBlocks[0][1] == 3 * 32 + 12 && w.JournalAt == at + 1);
        // written, read back as the game reads it
        string data4 = Path.Combine(folder, "world_data");
        Directory.CreateDirectory(data4);
        string assets4 = Path.Combine(data4, "zelda3_assets.dat");
        w.SpritesModel.WriteTo(assets4, copy: true);
        var db4 = GameDatabase.Read(assets4);
        Check("written in the database (world.mirrorBlocks)", db4.World?.MirrorBlocks is { Length: 1 } mb && mb[0][0] == 10);
        Pump(w.UndoStep(true)); Settle();
        Check("undone: none", w.TestMirrorBlocks.Length == 0);
        Pump(w.TestMirrorView(false)); Settle();

        // ---- 4.E: the tiles' types, new tiles, animated tiles
        var tiles = w.TilesModel;
        Check("the game's tiles read (kMap16ToMap8, kMap8DataToTileAttr)", tiles.Count == OverworldTiles.GameTiles && tiles.GameCount == OverworldTiles.GameTiles, $"{tiles.Count}");
        OpenArea(Kak);
        w.TestTypesView(true); Settle();
        Snap(w, P("types"));
        if (w.TypesOverlay is { } tov) SavePng(tov, P("types_overlay"));
        var kt = w.TestTiles(Kak);
        // a tile of plain ground beside a wall's tile
        PixelPoint? wallCell = null, groundCell = null;
        for (int y = 0; y < kt.GetLength(0) && (wallCell == null || groundCell == null); y++)
            for (int x = 0; x < kt.GetLength(1); x++)
            {
                var ty = tiles.Types(kt[y, x]);
                if (wallCell == null && ty.All(a => a == 0x01)) wallCell = new PixelPoint(x, y);
                if (groundCell == null && ty.All(a => a == 0x00) && x > 2 && y > 2) groundCell = new PixelPoint(x, y);
            }
        Check("the view: Kakariko's squares by type (a wall, ground)", w.TypesOn && wallCell != null && groundCell != null, $"{wallCell} {groundCell}");
        w.TestChooseTypeCell(groundCell.Value); Settle();
        Snap(w, P("tilecard"));
        int gt = kt[groundCell.Value.Y, groundCell.Value.X], sq = tiles.Square(gt, 0) & 0x1ff;
        at = w.JournalAt;
        w.TestSetSquareType(sq, 0x08); Settle();
        var beh = GameEngine.Run(() => Triforge.Api.Game.World.Overworld.Map16Behaviors(gt));
        Pump(beh);
        Check("a square made deep water: one step, every tile with it, the game's engine reads it", tiles.TypeOf(sq) == 0x08 && w.JournalAt == at + 1 && beh.Result[0] == 0x08 && tiles.TilesWith(sq) >= 1,
            $"square {sq:X3}: {tiles.TilesWith(sq)} tiles, game {string.Join(",", beh.Result.Select(b => b.ToString("X2")))}");
        Pump(w.UndoStep(true)); Settle();
        Check("undone: ground again", tiles.TypeOf(sq) == 0x00 && !tiles.Changed);
        // a new tile: the ground tile's squares, the first flipped across
        var words = Enumerable.Range(0, 4).Select(q => tiles.Square(gt, q)).ToArray();
        words[0] ^= 0x4000; words[3] = tiles.Square(kt[wallCell.Value.Y, wallCell.Value.X], 3);
        at = w.JournalAt;
        var made = w.TestMakeTile(words); Pump(made); Settle();
        int id = made.Result;
        Check("a tile made of four squares: after the game's, in the palette (Made here), the pencil's, one step", id == OverworldTiles.GameTiles && tiles.Count == id + 1 && w.PaletteMade.Contains(id) && w.BrushTile == id && w.JournalAt == at + 1,
            $"{id}; made {string.Join(",", w.PaletteMade)}");
        var same = w.TestMakeTile(words); Pump(same); Settle();
        Check("the same squares again: the same tile, nothing added", same.Result == id && tiles.Count == id + 1 && w.JournalAt == at + 1, $"{same.Result} {tiles.Count} {w.JournalAt - at} {w.UndoLabel(true)}");
        w.TestTypesView(false); Settle();
        w.TestPaintAt(new PixelPoint(groundCell.Value.X, groundCell.Value.Y), PaintTool.Pencil); Settle();
        Check("painted on Kakariko with the game's picture of it", w.TestTiles(Kak)[groundCell.Value.Y, groundCell.Value.X] == id && w.OpenPicture.TilePictures.ContainsKey(id));
        Snap(w, P("madetile"));
        string data5 = Path.Combine(folder, "tiles_data");
        Directory.CreateDirectory(data5);
        string path5 = Path.Combine(data5, "zelda3_assets.dat");
        File.WriteAllBytes(path5, w.TestBytes());
        var file5 = new GameDataFile(path5);
        var back5 = new OverworldTiles(file5);
        var maps5 = new OverworldMaps(file5);
        Check("written and read back: the tile and the map with it", back5.Count == id + 1 && back5.Square(id, 0) == words[0] && maps5.Tiles(Kak, true)[groundCell.Value.Y, groundCell.Value.X] == id);
        Pump(w.UndoStep(true)); Settle(); Pump(w.UndoStep(true)); Settle();
        Check("undone: the map, then the tile", tiles.Count == OverworldTiles.GameTiles && w.TestTiles(Kak)[groundCell.Value.Y, groundCell.Value.X] == gt && w.PaletteMade.Count == 0, $"{tiles.Count}");
        // the window: a square clicked, the tile made
        var open = w.TestOpenNewTile(words);
        for (int i = 0; i < 300 && w.TileWindow == null; i++) Pump(Task.Delay(10));
        if (w.TileWindow is { } tw)
        {
            Snap(tw, P("newtile"));
            tw.TestClickSquare(1, 0x05);
            tw.TestMake();
        }
        Pump(open); Settle();
        Check("the window: a square chosen in the area's squares, the tile made", w.BrushTile == OverworldTiles.GameTiles && (tiles.Square(w.BrushTile, 1) & 0x3ff) == 0x05, $"{w.BrushTile}");
        Pump(w.UndoStep(true)); Settle();
        // the water moves
        OpenArea(0x35);
        int animated = w.AnimatedCells();
        Check("Lake Hylia's water animated as the game does (its 2nd and 3rd frames)", animated > 50 && w.AnimDiffers(), $"{animated} tiles");
        // ---- 4.G: an entrance and its door
        var ways = w.GameDoorWays();
        var never = ways.Where(x => x.Way == MainWindow.DoorWay.Never).ToList();
        Check("every entrance of the game: Link goes in (its doorway, its secret, its area's event)", never.Count == 0 && ways.Count > 100,
            $"{ways.Count(x => x.Way == MainWindow.DoorWay.Doorway)} doorways, {ways.Count(x => x.Way == MainWindow.DoorWay.BySecret)} by a secret, {ways.Count(x => x.Way == MainWindow.DoorWay.ByEvent)} by an event; never: {string.Join(" ", never.Select(x => $"{x.Door.Area:X2}@{x.Door.X},{x.Door.Y}"))}");
        OpenArea(Kak);
        Check("the doors of Kakariko's graphics to draw (the game's own)", w.DoorStampCount >= 3, $"{w.DoorStampCount}");
        var kb = (int[,])w.TestTiles(Kak).Clone();
        w.DrawDoorOn = true;
        Pump(w.TestPlace(MainWindow.PlaceKind.Entrance, 0, new PixelPoint(groundCell.Value.X + 1, groundCell.Value.Y + 1))); Settle();
        var newDoor = w.EventsModel.Entrances.Last();
        Check("an entrance put on the grass: a door drawn with it, Link goes in", w.TestWayIn(newDoor) == MainWindow.DoorWay.Doorway && !SameTiles(kb, w.TestTiles(Kak)), $"{newDoor.X},{newDoor.Y}");
        Snap(w, P("doordrawn"));
        w.TestLinkCancel(); Settle();
        Check("the assistant cancelled: the entrance and its door gone", SameTiles(kb, w.TestTiles(Kak)) && !w.EventsModel.Entrances.Contains(newDoor));
        // a game's door painted over: marked, drawn again
        var kd = ways.First(x => x.Door.Area == Kak && x.Way == MainWindow.DoorWay.Doorway).Door;
        w.TestBrush(kt[groundCell.Value.Y, groundCell.Value.X]);
        for (int y = kd.Y - 1; y <= kd.Y + 1; y++) for (int x = kd.X; x <= kd.X + 1; x++) w.TestPaintAt(new PixelPoint(x, y), PaintTool.Pencil);
        Settle();
        w.SetEventMode(true); Settle();
        Check("its doorway painted over: Link never goes in, the mark says it (!)", w.TestWayIn(kd) == MainWindow.DoorWay.Never && w.WarningMarks == 1, $"{w.WarningMarks}");
        w.TestChooseEvent(kd); Settle();
        Snap(w, P("doorwarning"));
        at = w.JournalAt;
        w.TestDrawDoor(kd, 0); Settle();
        Check("a door drawn from its card: Link goes in again, one step", w.TestWayIn(kd) == MainWindow.DoorWay.Doorway && w.WarningMarks == 0 && w.JournalAt == at + 1);
        for (int i = 0; i < 7; i++) { Pump(w.UndoStep(true)); Settle(); }
        Check("undone: the game's door", SameTiles(kb, w.TestTiles(Kak)) && w.TestWayIn(kd) == MainWindow.DoorWay.Doorway);
        w.SetEventMode(false); Settle();

        // ---- 4.F: a person's own decor objects
        OpenArea(Kak);
        var kk = w.TestTiles(Kak);
        at = w.JournalAt;
        w.TestKeepSelection(new PixelRect(10, 10, 3, 2), "Fence"); Settle();
        var dec = w.DecorModel;
        Check("tiles chosen kept as an object: named, with the area's graphics, first in My objects, one step", dec.Objects.Count == 1 && dec.Objects[0].Look == w.OpenPicture.Look && w.MyObjectNames.SequenceEqual(new[] { "Fence" }) && w.JournalAt == at + 1,
            string.Join(",", w.MyObjectNames));
        w.TestChooseMyObject(0); Settle();
        Check("chosen in the palette: the pencil paints it", w.BrushStamp.GetLength(0) == 2 && w.BrushStamp.GetLength(1) == 3 && w.BrushStamp[1, 2] == kk[11, 12]);
        w.TestRenameMyObject(0, "Big fence"); Settle();
        w.TestKeepObject("Tree", w.OpenPicture.Objects[0].Stamp); Settle();
        Check("renamed; a found object kept too (first)", w.MyObjectNames.SequenceEqual(new[] { "Tree", "Big fence" }), string.Join(",", w.MyObjectNames));
        w.TestMoveMyObjectFirst(1); Settle();
        Check("put first", w.MyObjectNames.SequenceEqual(new[] { "Big fence", "Tree" }));
        w.ShowTab(SideTab.Place); Settle();
        Snap(w, P("myobjects"));
        w.TestDeleteMyObject(1); Settle();
        Check("deleted", w.MyObjectNames.SequenceEqual(new[] { "Big fence" }));
        Pump(w.UndoStep(true)); Settle();
        Check("undone: back", w.MyObjectNames.SequenceEqual(new[] { "Big fence", "Tree" }));
        string decorData = Path.Combine(folder, "decor_data", "zelda3_assets.dat");
        Directory.CreateDirectory(Path.GetDirectoryName(decorData)!);
        w.DecorModel.WriteBeside(decorData);
        var decBack = DecorBook.Beside(decorData);
        Check("written beside the game data and read back", decBack.Objects.Select(o => o.Name).SequenceEqual(new[] { "Big fence", "Tree" }) && decBack.Objects[0].Stamp[1, 2] == kk[11, 12]);
        OpenArea(0x5e);
        Check("not shown with other graphics (the Dark World)", w.OpenPicture.Look != w.DecorModel.Objects[0].Look && w.MyObjectNames.Count == 0, $"look {w.OpenPicture.Look}");

        // ---- 4.H: the world map (X), its marks and names
        int marksShown = -1, namesShown = -1, darkMarks = -1;
        w.TestWorldMapWindow = win =>
        {
            win.Show(); Settle();
            win.TestStep(3); Settle();
            marksShown = win.MarksShown; namesShown = win.NamesShown;
            Snap(win, P("worldmap"));
            win.TestStep(7); Settle();
            darkMarks = win.MarksShown;
            Snap(win, P("worldmap_dark"));
            win.TestStep(0);
            win.TestMoveMark(0, 0x400, 0x300);
            win.TestStep(3);
            win.TestIcon(1, 0x6434);
            win.TestTakeAway(2);
            win.TestMoveName(0, 0x100, 0x120);
            win.TestRename(1, "My Mountain");
            win.TestAddName("A new place");
            win.TestOk();
        };
        at = w.JournalAt;
        Pump(w.EditWorldMap()); Settle();
        var pics = w.WorldMapModel;
        Check("the world map as the game draws it, both worlds, the icons of its marks", pics?.Maps[0] != null && pics.Maps[1] != null && pics.Icons.Count == GameEngine.MapIcons.Length
            && pics.Maps[0].Bgra.AsSpan().SequenceEqual(pics.Maps[1].Bgra) == false && pics.Icons.Values.All(i => i.Bgra.Where((b, k) => k % 4 == 3).Any(b => b != 0)));
        Check("the pendants' step: its 4 marks (the pendants, the sword) on the map, the Light World's 13 names", marksShown == 4 && namesShown == 13, $"{marksShown} marks, {namesShown} names");
        Check("the crystals' step: on the Dark World, its 7 marks", darkMarks == 7, $"{darkMarks}");
        var mm = w.TestMapMarks;
        var mn = w.TestMapNames;
        Check("marks moved, changed, taken away; names moved, renamed, added: in the database, one step",
            mm != null && mm[0][0][0] == 0x400 && mm[0][0][1] == 0x300 && mm[3][1][2] == 0x6434 && mm[3][2][0] == -1 && mn != null && mn.Count == 24
            && mn[0].X == 0x100 && mn[1].Name == "My Mountain" && mn.Last().Name == "A new place" && w.JournalAt == at + 1, $"{mn?.Count}");
        w.SpritesModel.WriteTo(assets4, copy: true);
        var db8 = GameDatabase.Read(assets4);
        Check("written in the database (world.mapMarks, world.mapNames)", db8.World?.MapMarks is { Length: 9 } wm && wm[3][2][0] == -1 && db8.World.MapNames?.Count == 24);
        // the game's own marks read back as the editor shows them (its tables: x -1 where there is none)
        var gm = Triforge.ZeldaGame.Messaging.GameMapMarks();
        Check("the game's marks: the X to the castle first, the 7 crystals", gm[0][0][2] == 0 && gm[0][0][0] == 0x7ff && gm[7].All(m => m[0] >= 0 && m[2] == 0x6434) && gm[0][1][0] == -1);
        Pump(w.UndoStep(true)); Settle();
        Check("undone: the game's map", w.TestMapMarks == null && w.TestMapNames == null);
        // nothing changed: no step
        w.TestWorldMapWindow = win => { win.Show(); Settle(); win.TestOk(); };
        at = w.JournalAt;
        Pump(w.EditWorldMap()); Settle();
        Check("OK with nothing changed: no step", w.JournalAt == at && w.TestMapMarks == null);
        w.TestWorldMapWindow = null;
        Log($"ow4: {ok} OK, {failed} FAILED of {n}");
    }
}
