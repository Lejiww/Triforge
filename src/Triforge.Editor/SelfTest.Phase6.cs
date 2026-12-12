using Avalonia;
using Avalonia.Input;
using Avalonia.Threading;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

/// <summary>
/// <c>--phase6</c> (GD Editor 2, phase 6): the database's new pages on an empty project - System (the project's name,
/// its title: simple, then a picture of its own), Common events, an own item (Items), a new enemy (New... on the
/// Enemies, its own look), a tileset from a PNG (Tilesets: its tiles' types) - then the tileset given to the project's
/// map, one of its tiles painted, all saved and read back from the files.
/// </summary>
internal static partial class SelfTest
{
    private static void Phase6(MainWindow w, string folder, string assets, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"phase6 {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle(int k = 12) { for (int i = 0; i < k; i++) Pump(Task.Delay(25)); }
        var g = w.MapGrid;
        void Click(PixelPoint c) { g.TestMove(c); g.TestButton(MouseButton.Left, c); g.TestUp(c); Settle(); }
        Settle(40);

        // pictures of the test's own: a title (256 x 224), an icon (16 x 16), a tileset of 3 tiles (48 x 16: red, blue, a cross)
        string pics = Path.Combine(folder, "phase6_pics");
        Directory.CreateDirectory(pics);
        uint Rgb(int r, int gg, int b) => (uint)(r | gg << 8 | b << 16 | 0xff << 24);
        var title = new uint[256 * 224];
        for (int i = 0; i < title.Length; i++) title[i] = Rgb(40 + i % 256 / 2, 20, 90 + i / 256 / 3);
        string titlePng = Path.Combine(pics, "title.png"); Png.Write(titlePng, title, 256, 224);
        var icon = Enumerable.Repeat(Rgb(250, 200, 40), 256).ToArray();
        string iconPng = Path.Combine(pics, "wand.png"); Png.Write(iconPng, icon, 16, 16);
        var set = new uint[48 * 16];
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 48; x++)
                set[y * 48 + x] = x < 16 ? Rgb(200, 40, 40) : x < 32 ? Rgb(40, 80, 220) : (x - 32 == y || 47 - x == y) ? Rgb(255, 255, 255) : Rgb(20, 120, 40);
        string setPng = Path.Combine(pics, "tiles.png"); Png.Write(setPng, set, 48, 16);

        SpriteEntry made = null;
        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle(40);
            // ---- System
            win.ShowCategory("System"); Settle(20);
            Check("System: an empty project's title is the simple one, its name shown", win.TabShown == "System" && win.TestTitleMode == "", win.TabShown);
            win.TestProjectName("Le Test"); Settle(5);
            Check("the project's name changed from the page", w.World.Name == "Le Test", w.World.Name);
            Snap(win, Path.Combine(folder, "phase6_system.png"));
            Pump(win.TestChooseTitlePicture(titlePng)); Settle(10);
            Check("a picture of its own chosen: the title is that picture", win.TestTitleMode == "picture" && win.SpritesModel.More.TitlePicture == titlePng);
            Snap(win, Path.Combine(folder, "phase6_system_picture.png"));
            // ---- Common events
            win.ShowCategory("Common events"); Settle(20);
            Check("Common events: a page of the database", win.TabShown == "Common events");
            // ---- an own item
            win.ShowCategory("Items"); Settle(20);
            var wand = win.TestNewOwnItem("Wand", "firerod", 0, iconPng); Settle(10);
            Check("an own item: Wand, the fire rod's shot, its icon; in the events' lists", wand.Id == 1 && Triforge.Api.EventCommands.OwnItemNames.TryGetValue(1, out var wn) && wn == "Wand");
            Snap(win, Path.Combine(folder, "phase6_items.png"));
            // ---- a new enemy: New... on the Enemies, then its own look
            win.ShowCategory("Enemies"); Settle(20);
            var octo = win.SpritesModel.All.First(x => x.Id == 0x08);
            made = win.TestNewFrom(octo); Settle(30);
            Check("New... made an enemy of its own behaving as the Octorok, named New Octorok", made != null && made.Variant > 0 && made.Id == 0x08 && made.Name.StartsWith("New Octorok"), made?.Name);
            Pump(win.TestLookOf(made)); Settle(20);
            win.MakeLook(); Settle(20);
            Check("its own look made (the type's pictures copied, to draw over)", made.Look != null && made.Look.Pictures.Count > 0 && octo.Look == null, $"{made.Look?.Pictures.Count} pictures");
            // (its pictures turned red, where opaque: to be told from the game's in the game)
            foreach (var pic in made.Look.Pictures) for (int i = 0; i < pic.Length; i++) if ((pic[i] >> 24) >= 128) pic[i] = 0xff2020e0u;
            win.Checkpoint();
            Snap(win, Path.Combine(folder, "phase6_enemy.png"));
            // ---- a tileset from a PNG
            win.ShowCategory("Tilesets"); Settle(20);
            Pump(win.TestImportTileset(setPng)); Settle(20);
            var ts = w.World.Tilesets?.FirstOrDefault();
            Check("a tileset from a PNG: 3 tiles, all ground", ts != null && ts.Types.Length == 3 && ts.Types.All(t => t == 0) && ts.Name == "tiles", $"{ts?.Name} {ts?.Types?.Length}");
            w.SetTilesetType(ts.Id, 1, 0x08); win.Checkpoint(); Settle(5);
            Check("its blue tile given deep water", ts.Types[1] == 0x08);
            win.ShowCategory("Tilesets"); Settle(20);
            Snap(win, Path.Combine(folder, "phase6_tilesets.png"));
            win.Accept();
            Settle();
        };
        Pump(w.EditDatabase()); Settle();
        w.TestDatabaseWindow = null;

        // ---- the map takes the tileset, its blue tile painted
        var fm = w.World.Map(1);
        w.ChangeField(1, fm.Name, fm.Folder, fm.Width, fm.Height, fm.Look, fm.Music, fm.Weather, 1); Settle(20);
        Pump(w.Open(FindNode(w, MapKind.Field, 1))); Settle(30);
        w.ShowTab(SideTab.Place); Settle();
        w.ShowPalette(false); Settle();
        w.ChooseTiles(0, new PixelRect(1, 0, 1, 1));
        int brush = w.Brush?[0, 0] ?? -1;
        Check("the palette's first family: the tileset's tiles", brush == BookMap.OwnBase + 1, $"{brush:X}");
        w.SetTool(PaintTool.Pencil);
        Click(new PixelPoint(3, 3));
        Check("its blue tile painted on the map", w.OpenTiles[3, 3] == BookMap.OwnBase + 1, $"{w.OpenTiles[3, 3]:X}");
        w.TestTypesView(true); Settle(10);
        Check("the Types view shows it deep water", w.TestTypesAt(3, 3) == 0x08);
        w.TestTypesView(false); Settle(5);
        Snap(w, Path.Combine(folder, "phase6_map.png"));

        // ---- the new enemy put where the game has an Octorok (an area's list, the story's middle)
        var ow = w.EventsModel;
        (int Area, int Index) at = (-1, -1);
        for (int a = 0; a < 0x40 && at.Area < 0; a++) { var l = ow.Sprites(a, 1); for (int i = 0; i < l.Count; i++) if (l[i].Type == 0x08) { at = (a, i); break; } }
        if (at.Area >= 0)
        {
            var list = ow.Sprites(at.Area, 1).ToList();
            list[at.Index] = list[at.Index] with { Variant = made.Variant };
            ow.SetSprites(at.Area, 1, list);
        }
        var oct = at.Area >= 0 ? ow.Sprites(at.Area, 1)[at.Index] : null;
        Check("the new enemy put in place of an Octorok", oct?.Variant == made?.Variant, $"area {at.Area:X2} tile {oct?.X},{oct?.Y}");
        Log($"phase6 octorok at a:{at.Area:X2}:{oct?.X}:{oct?.Y}");

        // ---- saved, read back
        Check("saved", w.Save());
        string dir = Path.GetDirectoryName(assets);
        var db = Triforge.Modding.GameDatabase.Read(assets);
        Check("the database: the title a picture, its file beside", db.Project?.Title == "picture" && db.Project.TitlePicture == "system/title.png" && File.Exists(Path.Combine(dir, "zelda3_database", "system", "title.png")));
        Check("the database: the own item and its icon", db.OwnItems?.Count == 1 && db.OwnItems[0].Does == "firerod" && File.Exists(Path.Combine(dir, "zelda3_database", "items", "own_1.png")));
        Check("the database: the new enemy and its look's pictures, where it is put", db.Variants?.Values.Any(v => v.Base == 0x08 && v.Look != null) == true && File.Exists(Path.Combine(dir, "zelda3_database", $"own_{made?.Variant}.png"))
            && db.Placed?.ContainsValue(made.Variant) == true, string.Join(",", db.Placed?.Keys ?? Enumerable.Empty<string>()));
        var book = WorldBook.Beside(assets);
        Check("the project: its name, its tileset and its picture, the map's tile", book.Name == "Le Test" && book.Tilesets?.Count == 1 && File.Exists(Path.Combine(dir, "zelda3_tilesets", "1.png"))
            && book.Map(1)?.Tileset == 1 && book.Map(1).GetTiles()[3 * book.Map(1).Width + 3] == BookMap.OwnBase + 1);
        Log($"phase6: {ok} OK, {failed} FAILED of {ok + failed}");
    }
}
