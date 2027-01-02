using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    /// <summary>
    /// --moretilesets: three own tilesets and a game area's tiles on one map, each on its tab; painted, saved, read again,
    /// put on the ground by the game's own loader, given to another project with the map, taken off and added again.
    /// </summary>
    private static void MoreTilesetsTest(MainWindow w, string folder, string assets, Action<string> log)
    {
        int passed = 0;
        void Check(string name, bool ok, string more = "") { log($"more tilesets: {(ok ? "PASS" : "FAIL")} {name}{(more.Length > 0 ? $" ({more})" : "")}"); if (ok) passed++; }
        void Settle(int ms = 400) => Pump(Task.Delay(ms));
        string pics = Path.Combine(folder, "pictures");
        Directory.CreateDirectory(pics);
        uint Rgb(int r, int g, int b) => (uint)(r | g << 8 | b << 16 | 0xff << 24);
        // pictures of the test's own: plain tiles in one color family, each a little lighter
        string Make(string name, int columns, int rows, Func<int, uint> color)
        {
            var px = new uint[columns * 16 * rows * 16];
            for (int y = 0; y < rows * 16; y++)
                for (int x = 0; x < columns * 16; x++)
                    px[y * columns * 16 + x] = (x % 16 == 0 || y % 16 == 0) ? Rgb(20, 20, 20) : color(y / 16 * columns + x / 16);
            string path = Path.Combine(pics, name + ".png");
            Png.Write(path, px, columns * 16, rows * 16);
            return path;
        }
        string houses = Make("Houses", 4, 2, i => Rgb(120 + i * 15, 40, 40)), trees = Make("Trees", 20, 3, i => Rgb(30, 80 + i * 2, 50)), caves = Make("Caves", 8, 1, i => Rgb(60, 60, 90 + i * 18));

        var field = FindNode(w, MapKind.Field, 1);
        w.Select(field); Pump(w.Open(field)); Settle();
        w.SetLayer(EditLayer.Lower); Settle();
        var m = w.World.Map(1);
        Check("a new map: the game's tiles and the ones used last", string.Join(" ", w.TestTabs) == "look recent" && w.TestTab == "look", string.Join(" ", w.TestTabs));
        Check("the button to add a tileset", w.TilesetTabRow.OfType<Button>().Any(b => b.Name == "AddTileset" && b.IsEffectivelyVisible));

        // ---- three pictures
        int a = w.AddPicture(houses); Settle();
        Check("the first picture is the map's tileset", m.Tileset == a && m.MoreTilesets == null && w.TestTab == "set:" + a, w.TestTab);
        int b = w.AddPicture(trees); Settle();
        int c = w.AddPicture(caves); Settle();
        m = w.World.Map(1);
        Check("the second and the third beside it", m.Tileset == a && m.MoreTilesets?.SequenceEqual(new[] { b, c }) == true && w.TestTabs.Count == 5, string.Join(" ", w.TestTabs));
        var sets = w.World.TilesetsOf(m).ToList();
        Check("their tiles have numbers apart", sets[0].First == 0 && sets[1].First >= BookTileset.FirstAdded && sets[2].First >= sets[1].First + 60, string.Join(" ", sets.Select(s => s.First)));

        // ---- a tile of each, from its tab
        int Paint(int set, int tile, PixelPoint at)
        {
            w.TestTab = "set:" + set; Settle(150);
            int k = Enumerable.Range(0, w.SectionCount).First(i => w.SectionIds(i).Any(t => t >= BookMap.OwnBase));
            int columns = set == b ? 20 : set == a ? 4 : 8;
            w.ChooseTiles(k, new PixelRect(tile % columns, tile / columns, 1, 1));
            w.SetTool(PaintTool.Pencil);
            w.MapGrid.TestPress(at, false); w.MapGrid.TestRelease(at); Settle(150);
            return w.OpenTiles[at.Y, at.X];
        }
        int First(int set) => w.World.TilesetsOf(w.World.Map(1)).First(s => s.Set.Id == set).First;
        Check("a tile of the first painted", Paint(a, 5, new(3, 3)) == BookMap.OwnBase + 5);
        Check("a tile of the second, 20 tiles wide as its picture", Paint(b, 47, new(5, 3)) == BookMap.OwnBase + First(b) + 47, $"{w.OpenTiles[3, 5]:x}");
        Check("a tile of the third", Paint(c, 6, new(7, 3)) == BookMap.OwnBase + First(c) + 6);
        // a stamp of several tiles out of the wide one
        w.TestTab = "set:" + b; Settle(150);
        int section = Enumerable.Range(0, w.SectionCount).First(i => w.SectionIds(i).Any(t => t >= BookMap.OwnBase));
        w.ChooseTiles(section, new PixelRect(17, 1, 3, 2));
        w.MapGrid.TestPress(new(10, 3), false); w.MapGrid.TestRelease(new(10, 3)); Settle(150);
        Check("3 × 2 tiles of it as one stamp", Enumerable.Range(0, 2).All(y => Enumerable.Range(0, 3).All(x => w.OpenTiles[3 + y, 10 + x] == BookMap.OwnBase + First(b) + (1 + y) * 20 + 17 + x)));
        Snap(w, Path.Combine(folder, "tilesets_1.png"));
        Check("each drawn with its own picture", w.OpenPicture.TilePictures[w.OpenTiles[3, 5]][8 * 16 + 8] == Rgb(30, 80 + 94, 50) && w.OpenPicture.TilePictures[w.OpenTiles[3, 7]][8 * 16 + 8] == Rgb(60, 60, 90 + 108));
        w.TestTab = "recent"; Settle(200);
        Check("the ones used last on their tab", FindControl<WrapPanel>(w, "RecentTiles")?.Children.Count == 4, $"{FindControl<WrapPanel>(w, "RecentTiles")?.Children.Count}");
        Snap(w, Path.Combine(folder, "tilesets_2_recent.png"));

        // ---- what Link meets there
        w.SetTilesetType(b, 47, 0x01); w.SetTilesetType(c, 6, 0x08); Settle();
        Check("a wall of the second, water of the third", w.World.TypesOf(w.World.Map(1)) is { } types && types[First(b) + 47] == 0x01 && types[First(c) + 6] == 0x08);

        // ---- the tiles of another place of the game
        w.AddArea(0x1b); Settle();
        Check("a place of the game on a tab of its own", w.TestTab == "area:27" && w.World.Map(1).MoreAreas?.SequenceEqual(new[] { 0x1b }) == true, w.TestTab);
        Pump(w.UndoStep(true)); Settle();
        Check("undone: its tab gone", !w.TestTabs.Contains("area:27") && w.World.Map(1).MoreAreas == null, string.Join(" ", w.TestTabs));
        Pump(w.UndoStep(false)); Settle();
        Check("done again", w.TestTabs.Contains("area:27"));
        Snap(w, Path.Combine(folder, "tilesets_3_area.png"));

        // ---- the window
        Pump(w.AddTilesetWindow()); Settle(1500);
        var window = w.TilesetWindowShown;
        Check("the window lists the game's places", window != null && FindControl<WrapPanel>(window, "GameTilesets")?.Children.Count > 15, $"{(window == null ? -1 : FindControl<WrapPanel>(window, "GameTilesets")?.Children.Count)}");
        if (window != null)
        {
            Snap(window, Path.Combine(folder, "tilesets_4_window.png"));
            FindControl<TextBox>(window, "FindTileset").Text = "kakariko"; Settle(300);
            Check("a place found by its name", FindControl<WrapPanel>(window, "GameTilesets").Children.OfType<Button>().Count() is > 0 and < 4);
            window.Close(); Settle();
        }

        // ---- saved and read again; the game's loader
        var painted = (int[,])w.OpenTiles.Clone();
        Check("saved", w.Save());
        var saved = WorldBook.Beside(assets);
        Check("the project's file has all three", saved.Map(1).MoreTilesets?.Count == 2 && saved.TilesetsOf(saved.Map(1)).Count() == 3 && saved.Map(1).GetTiles().SequenceEqual(painted.Cast<int>()));
        var game = GameEngine.Run(() => InGame(assets, painted));
        Pump(game);
        Check("the game puts every own tile on the ground", game.Result.Tiles == 4 * painted.Cast<int>().Count(t => t >= BookMap.OwnBase), $"{game.Result.Tiles}");
        Check("the game: a wall and water where they are painted", game.Result.Wall == 0x01 && game.Result.Water == 0x08, $"{game.Result.Wall:x} {game.Result.Water:x}");

        // ---- the map given to somebody
        w.TestSharePath = Path.Combine(folder, "Three.tfmap");
        Pump(w.TestExportMap());
        var alone = MainWindow.ReadShared(w.TestSharePath);
        w.TestSharePath = null;
        int before = w.World.Tilesets.Count;
        Pump(w.Import(alone, MainWindow.ImportTo.New)); Settle();
        var got = w.World.Maps[^1];
        Check("imported: a map with three tilesets", w.World.TilesetsOf(got).Count() == 3, $"{w.World.TilesetsOf(got).Count()} of {w.World.Tilesets.Count}, {before} before");
        Check("and the same pictures", Enumerable.Range(0, 30).All(x => w.OpenPicture.TilePictures[w.OpenTiles[3, x]].SequenceEqual(PictureAt(x))));
        Pump(w.UndoStep(true)); Settle();

        // ---- taken off, added again
        field = FindNode(w, MapKind.Field, 1);
        w.Select(field); Pump(w.Open(field)); Settle();
        w.TakeTilesetOff(b); Settle();
        Check("taken off: its tab gone, the other two stay", !w.TestTabs.Contains("set:" + b) && w.TestTabs.Contains("set:" + c) && w.World.Tileset(b) != null, string.Join(" ", w.TestTabs));
        w.GiveTileset(b); Settle();
        Check("added again: its tiles are there again", w.OpenTiles[3, 5] == painted[3, 5] && w.OpenPicture.TilePictures[w.OpenTiles[3, 5]][8 * 16 + 8] == Rgb(30, 174, 50));

        // ---- the terrain brushes: new tiles of their own, the picture's tab stays
        w.SetTool(PaintTool.Pencil);
        var act = w.ShapePaint(); Settle(600);
        var hills = w.Shapes;
        hills.Material.SelectedItem = "Hills & ramps"; hills.Shape.SelectedIndex = 1;
        hills.CanvasMap.TestPress(new(14, 14), false); hills.CanvasMap.TestDrag(new(24, 24)); hills.CanvasMap.TestRelease(new(24, 24)); Pump(hills.Pending); Settle();
        Check("a hill ready to put on the map", hills.ApplyButton.IsEnabled, w.StateText);
        hills.ApplyButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); Pump(act); Settle(800);
        var sheet = w.World.Tileset(w.World.Map(1).Tileset);
        Check("its new tiles are in a tileset after the picture's", sheet.Id != a && sheet.From == a && sheet.FromCount == 8 && sheet.Types.Length > 8, $"{sheet.Id} from {sheet.From} {sheet.FromCount}/{sheet.Types.Length}");
        Check("the picture keeps its tab, the new ones have one", string.Join(" ", w.TestTabs) == $"look area:27 set:{a} set:{c} set:{b} set:{sheet.Id} recent" || string.Join(" ", w.TestTabs) == $"look area:27 set:{a} set:{b} set:{c} set:{sheet.Id} recent", string.Join(" ", w.TestTabs));
        Check("its tiles are drawn as before, and from the tab", w.OpenTiles[3, 3] == BookMap.OwnBase + 5 && Paint(a, 2, new(3, 5)) == BookMap.OwnBase + 2);
        w.TestTab = "set:" + sheet.Id; Settle(300);
        Snap(w, Path.Combine(folder, "tilesets_5_blended.png"));
        w.SetTilesetType(a, 2, 0x01);
        Check("what its tiles do is told to the blended ones too", w.World.TypesOf(w.World.Map(1))[2] == 0x01);

        // ---- a copy of the map
        int copy = w.CopyField(1); Settle();
        Check("a copy of the map has them all", w.World.TilesetsOf(w.World.Map(copy)).Count() == 3 && w.World.Map(copy).MoreAreas?.Count == 1);

        // ---- tiles copied to a map that has none of them: their tilesets come along
        w.Select(field); Pump(w.Open(field)); Settle();
        w.SetLayer(EditLayer.Lower);
        w.TestChooseTiles(new PixelRect(5, 3, 8, 2));
        Check("copied", w.CopySelection());
        int other = w.MakeField("Other", 0, 30, 30, 44, 0, 0, 0, null); Settle();
        var there = FindNode(w, MapKind.Field, other);
        w.Select(there); Pump(w.Open(there)); Settle();
        w.SetLayer(EditLayer.Lower);
        Pump(w.Paste(new PixelPoint(2, 2))); Settle(800);
        m = w.World.Map(other);
        Check("pasted on another map: the two tilesets it needs are added", w.World.TilesetsOf(m).Select(s => s.Set.Id).Order().SequenceEqual(new[] { b, c }) && w.TestTabs.Count(t => t.StartsWith("set:")) == 2, string.Join(" ", w.TestTabs));
        Check("the same pictures there", w.OpenPicture.TilePictures[w.OpenTiles[2, 2]][8 * 16 + 8] == Rgb(30, 174, 50) && w.OpenPicture.TilePictures[w.OpenTiles[2, 4]][8 * 16 + 8] == Rgb(60, 60, 198));
        Pump(w.UndoStep(true)); Settle();
        Check("one step back takes both away", !w.World.TilesetsOf(w.World.Map(other)).Any() && w.OpenTiles[2, 2] < BookMap.OwnBase);

        // ---- Vanilla: none of one's own
        w.Select(field); Pump(w.Open(field)); Settle();
        w.SetAuthoringStyle(true); Settle();
        Check("Allowed: Vanilla hides the own ones, not the game's", !w.TestTabs.Any(t => t.StartsWith("set:")) && w.TestTabs.Contains("area:27"), string.Join(" ", w.TestTabs));
        w.SetAuthoringStyle(false); Settle();
        log($"more tilesets: {passed} passed");

        uint[] PictureAt(int x)
        {
            int t = painted[3, x] - BookMap.OwnBase;
            if (t < 0) return w.OpenPicture.TilePictures[painted[3, x]];
            var (set, first) = w.World.TilesetsOf(w.World.Map(1)).Last(s => s.First <= t);
            return MainWindow.CutTiles(w.TilesetFile(set))[t - first];
        }
        static T FindControl<T>(Window win, string name) where T : Control => win.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == name && c.IsEffectivelyVisible);
        static (int Tiles, int Wall, int Water) InGame(string assets, int[,] painted)
        {
            if (!WorldBook.Apply(assets) || WorldBook.WorldOf(1) is not { } world) return (-1, 0, 0);
            var ground = Game.World.Tiles.OutdoorTiles(world, false)[1];
            return (ground.Count, Game.World.Tiles.OutdoorTile(world, 5 * 16 + 4, 3 * 16 + 4, 0xee), Game.World.Tiles.OutdoorTile(world, 7 * 16 + 4, 3 * 16 + 4, 0xee));
        }
    }
}
